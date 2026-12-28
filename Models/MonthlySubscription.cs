class MonthlySubscription : Subscription, IRenewable
{
    public MonthlySubscription(string service, decimal price) : base(service, price)
    {
        SetRenewalDate(DateTime.Today.AddMonths(1));
    }
    public int DaysUntilRenewable() => (NextRenewalDate - DateTime.Today).Days;
    public override decimal GetMonthlyCost() => Price;
    public decimal GetRenewalCost() => Price;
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