class YearlySubscription : Subscription, IRenewable
{
    public YearlySubscription(string service, decimal price) : base(service, price)
    {
        SetRenewalDate(DateTime.Today.AddYears(1));
    }
    public override decimal GetMonthlyCost() => Price / 12;
    public decimal GetRenewalCost() => Price;
    public int DaysUntilRenewable() => (NextRenewalDate - DateTime.Today).Days;
    public void Renew()
    {
        if (!IsActive)
        {
            Console.WriteLine("Cannot renew a cancelled subscription.");
            return;
        }
        SetRenewalDate(NextRenewalDate.AddMonths(1));
        Console.WriteLine($"{Service} renewed.");
    }
}