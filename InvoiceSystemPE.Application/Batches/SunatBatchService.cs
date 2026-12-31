using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Globalization;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Batches;

/// <summary>
/// Construye el lote que SUNAT exige para anular un comprobante aceptado.
/// </summary>
public sealed class SunatBatchService(ISunatBatchRepository sunatBatchRepository, IDocumentRepository documentRepository, IAuditLog audit, TimeProvider clock) : ISunatBatchService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<SunatBatchSummary>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var result = await sunatBatchRepository.ListAsync(cancellationToken);
        return ApiResponse<IReadOnlyList<SunatBatchSummary>>.Ok(result, AppResponseMessages.EndpointOperations.BatchesList, AppResponseCodes.Messages.EndpointOperations.BatchesList);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identifier">Valor de entrada 'identifier'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<SunatBatchDetail>> GetAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var batch = await sunatBatchRepository.GetAsync(identifier, cancellationToken);

        return batch is null ? ApiResponse<SunatBatchDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound014, AppResponseCodes.Messages.BusinessErrors.NotFound014) : ApiResponse<SunatBatchDetail>.Ok(batch, AppResponseMessages.EndpointOperations.BatchesGet, AppResponseCodes.Messages.EndpointOperations.BatchesGet);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="publicIdDocument">Valor de entrada 'publicIdDocument'.</param>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CreatedBatch>> VoidAsync(Guid publicIdDocument, VoidingRequest request, CancellationToken cancellationToken = default)
    {
        var document = await sunatBatchRepository.GetDocumentAsync(publicIdDocument, cancellationToken);
        if (document is null)
        {
            return ApiResponse<CreatedBatch>.NotFound(AppResponseMessages.BusinessErrors.NotFound001, AppResponseCodes.Messages.BusinessErrors.NotFound001);
        }

        if (document.Status is not (DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations))
        {
            return ApiResponse<CreatedBatch>.Conflict(AppResponseMessages.BusinessErrors.Conflict023, AppResponseCodes.Messages.BusinessErrors.Conflict023);
        }

        var reason = TextHelper.Clean(request?.Reason);
        if (reason is null || reason.Length > 100 || reason.Any(char.IsControl))
        {
            return ApiResponse<CreatedBatch>.Invalid("reason", AppResponseMessages.BusinessErrors.Validation058, AppResponseCodes.Messages.BusinessErrors.Validation058);
        }

        // Con la cuenta bloqueada (el mismo bloqueo que la emisión): un segundo pedido de baja del mismo comprobante
        // (doble clic, reintento o dos usuarios) espera al primero y ve su baja en proceso; una nota emitida al mismo
        // tiempo también se ve. Sin confirmar, cualquier rechazo deshace la transacción.
        await using var transaction = await documentRepository.StartTransactionAsync(cancellationToken);
        await documentRepository.BlockCompanyAccountAsync(document.CompanyId, cancellationToken);
        if (await sunatBatchRepository.VoidingInProcessAsync(document.Id, cancellationToken))
        {
            return ApiResponse<CreatedBatch>.Conflict(AppResponseMessages.BusinessErrors.Conflict179, AppResponseCodes.Messages.BusinessErrors.Conflict179);
        }

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(-5));

        // Plazo de 7 días, notas vigentes y nota de crédito total: las mismas reglas que muestra el detalle.
        var state = (await documentRepository.GetStatusAsync([document.Id], cancellationToken)).GetValueOrDefault(document.Id);
        var actions = DocumentOperationRules.Evaluate(document, state, today);
        if (!actions.CanVoid)
        {
            var message = actions.NotReasonVoid ?? AppResponseMessages.BusinessErrors.Conflict023;
            return ApiResponse<CreatedBatch>.Conflict(message, ReasonCode(message));
        }

        var reference = DateOnly.FromDateTime(document.IssueDate);
        if (document.DocumentType == DocumentType.Receipt)
        {
            var sequenceNumber = await sunatBatchRepository.NumberNextAsync(document.CompanyId, today, false, cancellationToken);
            var id = $"RC-{today.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{sequenceNumber}";
            var summary = new DailySummary { CompanyId = document.CompanyId, GenerationDate = today, ReferenceDate = reference, SequenceNumber = sequenceNumber, Identifier = id };
            summary.Details.Add(new DailySummaryLine { CompanyId = document.CompanyId, DocumentId = document.Id, Condition = ConditionSummary.Void });
            sunatBatchRepository.Add(summary);
            await sunatBatchRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterOperationAsync(AuditActions.RequestedVoidingDocument, document.CompanyId, nameof(Document), document.PublicId.ToString(),
                new { Batch = id, document.Series, document.Number }, cancellationToken);
            await transaction.ConfirmAsync(cancellationToken);
            return ApiResponse<CreatedBatch>.Ok(new CreatedBatch("summary", id, summary.Status), AppResponseMessages.DocumentOperations.CancellationRequested, AppResponseCodes.Messages.DocumentOperations.CancellationRequested);
        }

        var number = await sunatBatchRepository.NumberNextAsync(document.CompanyId, today, true, cancellationToken);
        var identifier = $"RA-{today.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{number}";
        var voiding = new VoidingCommunication { CompanyId = document.CompanyId, GenerationDate = today, ReferenceDate = reference, SequenceNumber = number, Identifier = identifier };
        voiding.Details.Add(new VoidingCommunicationLine { CompanyId = document.CompanyId, DocumentId = document.Id, Reason = reason });
        sunatBatchRepository.Add(voiding);
        await sunatBatchRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.RequestedVoidingDocument, document.CompanyId, nameof(Document), document.PublicId.ToString(),
            new { Batch = identifier, document.Series, document.Number, Reason = reason }, cancellationToken);
        await transaction.ConfirmAsync(cancellationToken);

        return ApiResponse<CreatedBatch>.Ok(new CreatedBatch("voiding", identifier, voiding.Status), AppResponseMessages.DocumentOperations.CancellationRequested, AppResponseCodes.Messages.DocumentOperations.CancellationRequested);
    }

    /// <summary>Código estable del motivo por el que no se puede dar de baja.</summary>
    /// <param name="message">Mensaje del motivo.</param>
    /// <returns>El código del mensaje.</returns>
    private static string ReasonCode(string message)
    {
        return message switch
        {
            AppResponseMessages.BusinessErrors.Conflict180 => AppResponseCodes.Messages.BusinessErrors.Conflict180,
            AppResponseMessages.BusinessErrors.Conflict181 => AppResponseCodes.Messages.BusinessErrors.Conflict181,
            AppResponseMessages.BusinessErrors.Conflict182 => AppResponseCodes.Messages.BusinessErrors.Conflict182,
            _ => AppResponseCodes.Messages.BusinessErrors.Conflict023
        };
    }
}