class FreeTrial : Subscription
{
    public int TrialDays { get; }

    public FreeTrial(string name, int trialDays) : base(name, 0)
    {
        if (trialDays <= 0)
            throw new ArgumentException("Trial days must be positive");

        TrialDays = trialDays;
        SetRenewalDate(DateTime.Today.AddDays(trialDays));
    }

    public override decimal GetMonthlyCost() => 0;

    public int DaysLeft() => (NextRenewalDate - DateTime.Today).Days;

    public override string GetSummary()
    {
        return $"{Service,-10} FREE TRIAL, {DaysLeft()} days left";
    }
}