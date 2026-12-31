namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Contrasta una orden con la propuesta aceptada sin confiar en datos del cliente.</summary>
public static class CustomOrderValidator
{
    /// <summary>Comprueba cuenta, aceptación, vigencia y condiciones comerciales.</summary>
    public static bool Matches(SubscriptionOrder order, Guid userId, DateTime instant, bool allowsZeroAmount = false)
    {
        var proposal = order?.CustomProposal;
        return order?.CustomProposalId is not null && proposal?.Request is not null
            && proposal.Id == order.CustomProposalId && proposal.Request.AccountId == order.AccountId && proposal.Request.WithdrawnAt is null
            && proposal.AcceptedBy == userId && proposal.AcceptedAt is not null && proposal.AcceptedAt <= instant
            && proposal.ReplacedAt is null && instant < proposal.ExpiresAt
            && (order.SourcePeriodId is null && order.Amount == proposal.Price || order.SourcePeriodId is not null && order.ChangeAcceptedBy == userId && order.ChangeAcceptedAt >= proposal.AcceptedAt
                && order.ProposedPeriodPrice == proposal.Price && order.QuoteExpiresAt is not null && order.QuoteExpiresAt <= proposal.ExpiresAt && instant < order.QuoteExpiresAt
                && (order.ChangeOnFinish == true && CorrectDuration(order, proposal) && order.ProposedCredit == 0 && order.ProposedCost == proposal.Price && order.Amount == proposal.Price
                    || order.ChangeOnFinish == false && order.ProposedStart is not null && order.ProposedEnd > order.ProposedStart && order.ProposedCredit >= 0 && order.ProposedCost >= order.ProposedCredit && order.Amount == order.ProposedCost - order.ProposedCredit))
            && order.PlanId == proposal.BasePlanId && order.PlanCode == proposal.BasePlanCode && order.PlanName == proposal.BasePlanName
            && order.Cycle == proposal.Cycle.ToString() && (order.Amount > 0 || allowsZeroAmount && order.Amount == 0)
            && order.MaxCompanies == proposal.MaxCompanies && order.MaxUsers == proposal.MaxUsers
            && order.MaxMonthlyDocuments == proposal.MaxDocuments && order.AllowsApi == proposal.AllowsApi;
    }

    /// <summary>Verifica que el origen y el cálculo sigan coincidiendo con la orden.</summary>
    public static bool MatchesWithPeriod(SubscriptionOrder order, SubscriptionPeriod period)
    {
        if (order?.CustomProposal is null || period is null || period.Id != order.SourcePeriodId || period.AccountId != order.AccountId || period.BlockedByPayment)
        {
            return false;
        }

        if (order.ChangeOnFinish == true)
        {
            return order.ProposedStart == period.End && CorrectDuration(order, order.CustomProposal);
        }

        if (order.ChangeOnFinish != false || order.ProposedStart is not { } start || order.ProposedEnd != period.End)
        {
            return false;
        }

        var calculation = CustomImprovementCalculation.Calculate(period, order.CustomProposal, start);
        return calculation is not null && order.ProposedCredit == calculation.Value.Credit && order.ProposedCost == calculation.Value.Cost && order.Amount == calculation.Value.Cost - calculation.Value.Credit;
    }

    private static bool CorrectDuration(SubscriptionOrder order, CustomPlanProposal proposal)
    {
        if (order.ProposedStart is not { } start || order.ProposedEnd is null)
        {
            return false;
        }

        var end = proposal.Cycle switch
        {
            InvoiceSystemPE.Common.Enums.BillingCycle.Monthly => start.AddMonths(1),
            InvoiceSystemPE.Common.Enums.BillingCycle.Annual => start.AddYears(1),
            _ => DateTime.MinValue
        };
        return order.ProposedEnd == end;
    }
}