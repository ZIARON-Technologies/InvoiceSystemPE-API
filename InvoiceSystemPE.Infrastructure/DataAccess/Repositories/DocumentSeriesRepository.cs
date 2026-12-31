using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Series de la empresa activa: el filtro por empresa de <see cref="AppDbContext"/> se aplica solo.</summary>
public sealed class DocumentSeriesRepository(AppDbContext db) : IDocumentSeriesRepository
{
    /// <summary>
    /// Todas las series de la empresa, opcionalmente de un solo tipo de documento.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<DocumentSeries>> ListAsync(string documentType, CancellationToken cancellationToken = default)
    {
        var query = db.Series.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(documentType))
        {
            query = query.Where(s => s.DocumentType == documentType);
        }

        return query.OrderBy(s => s.DocumentType).ThenBy(s => s.Code).ToListAsync(cancellationToken);
    }

    /// <summary>La serie del tipo y código indicados (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<DocumentSeries> GetAsync(string documentType, string code, CancellationToken cancellationToken = default)
    {
        return db.Series.FirstOrDefaultAsync(s => s.DocumentType == documentType && s.Code == code, cancellationToken);
    }

    /// <summary>
    /// Si la serie ya tiene algún comprobante emitido.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> HasDocumentsAsync(string documentType, string code, CancellationToken cancellationToken = default)
    {
        return db.Documents.AnyAsync(c => c.DocumentType == documentType && c.Series == code, cancellationToken);
    }

    /// <summary>
    /// Suma 1 al último número de la serie y devuelve el nuevo número. Debe llamarse dentro de una transacción
    /// (<see cref="IDocumentRepository.StartTransactionAsync"/>): la fila de la serie queda bloqueada hasta
    /// confirmar, así dos emisiones a la vez nunca toman el mismo número, y si la emisión falla el número se libera
    /// (no quedan saltos).
    /// </summary>
    /// <param name="seriesId">Valor de entrada 'seriesId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    /// <remarks>
    /// En SQL Server es una sola instrucción <c>UPDATE … OUTPUT</c>: suma y lee a la vez, y deja la fila bloqueada
    /// hasta que se confirme la transacción. Con el proveedor en memoria de las pruebas (que no tiene SQL ni
    /// bloqueos) se suma sobre la entidad y se guarda con el resto de cambios.
    /// </remarks>
    public async Task<int> TakeNumberNextAsync(int seriesId, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            var numbers = await db.Database
                .SqlQuery<int>($"UPDATE [Billing].[DocumentSeries] SET [LastNumber] = [LastNumber] + 1 OUTPUT inserted.[LastNumber] AS [Value] WHERE [Id] = {seriesId}")
                .ToListAsync(cancellationToken);
            return numbers.Count == 1 ? numbers[0] : throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message009, (object)(seriesId)));
        }

        var series = await db.Series.FirstAsync(s => s.Id == seriesId, cancellationToken);
        series.LastNumber++;

        return series.LastNumber;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="series">Valor de entrada 'series'.</param>
    public void Add(DocumentSeries series)
    {
        db.Series.Add(series);
    }

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}