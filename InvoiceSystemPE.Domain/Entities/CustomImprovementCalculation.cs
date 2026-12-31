namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Calcula una mejora inmediata sin alterar el período ni generar cargos.</summary>
public static class CustomImprovementCalculation
{
    /// <summary>Devuelve crédito y costo cuando la propuesta conserva los beneficios contratados.</summary>
    public static (decimal Credit, decimal Cost)? Calculate(SubscriptionPeriod period, CustomPlanProposal proposal, DateTime instant)
    {
        if (period is null || proposal is null || period.BlockedByPayment || period.Start > instant || period.End <= instant || period.End <= period.Start
            || period.Currency != proposal.Currency || period.Cycle != proposal.Cycle || (period.ValueForCredit ?? period.Amount) < 0
            || (period.CycleReferencePrice ?? period.Amount) < 0 || proposal.Price <= (period.CycleReferencePrice ?? period.Amount)
            || !KeepsLimit(period.MaxCompanies, proposal.MaxCompanies) || !KeepsLimit(period.MaxUsers, proposal.MaxUsers)
            || !KeepsLimit(period.MaxMonthlyDocuments, proposal.MaxDocuments) || period.AllowsApi && !proposal.AllowsApi)
        {
            return null;
        }

        var proportion = (decimal)(period.End - instant).Ticks / (period.End - period.Start).Ticks;
        var credit = decimal.Round((period.ValueForCredit ?? period.Amount) * proportion, 2, MidpointRounding.AwayFromZero);
        var cost = decimal.Round(proposal.Price * proportion, 2, MidpointRounding.AwayFromZero);
        return credit > cost ? null : (credit, cost);
    }

    private static bool KeepsLimit(int? previous, int? destination)
    {
        return destination is null || previous is not null && destination >= previous;
    }
}