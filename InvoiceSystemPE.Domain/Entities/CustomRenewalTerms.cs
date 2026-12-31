namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprueba que un período conserve la propuesta que autoriza su renovación.</summary>
public static class CustomRenewalTerms
{
    /// <summary>Devuelve el precio por ciclo si la propuesta fue aceptada y sus beneficios siguen vigentes.</summary>
    public static decimal? Price(SubscriptionPeriod period, Guid holder)
    {
        var proposal = period?.CustomProposal;
        if (period?.CustomProposalId is null || proposal?.Request is null || proposal.Id != period.CustomProposalId
            || proposal.Request.AccountId != period.AccountId || proposal.Request.WithdrawnAt is not null || proposal.ReplacedAt is not null
            || proposal.AcceptedBy != holder || proposal.AcceptedAt is null || proposal.RenewalPrice is null or <= 0
            || proposal.BasePlanId != period.Subscription.PlanId || proposal.BasePlanCode != period.PlanCode || proposal.BasePlanName != period.PlanName
            || proposal.Cycle != period.Cycle || proposal.Currency != period.Currency || proposal.MaxCompanies != period.MaxCompanies
            || proposal.MaxUsers != period.MaxUsers || proposal.MaxDocuments != period.MaxMonthlyDocuments || proposal.AllowsApi != period.AllowsApi)
        {
            return null;
        }

        return proposal.RenewalPrice;
    }
}