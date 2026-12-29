abstract class Subscription
{
    private bool isActive = true;
    private DateTime nextRenewalDate;
    public String Service { get; }
    public decimal Price { get; }
    public bool IsActive => isActive;
    public DateTime NextRenewalDate => nextRenewalDate;
    public int BillingDay { get; private set; } = DateTime.Today.Day;

    public void Restore(DateTime next, int billingDay, bool active)
    {
        nextRenewalDate = next;
        BillingDay = billingDay;
        isActive = active;
    }
    public virtual bool IsExpired => false;


    protected void AdvanceRenewalDate(int months)
    {
        DateTime next = nextRenewalDate.AddMonths(months);
        int day = Math.Min(BillingDay, DateTime.DaysInMonth(next.Year, next.Month));
        nextRenewalDate = new DateTime(next.Year, next.Month, day);
    }

    public Subscription(String service, decimal price)
    {
        if (string.IsNullOrWhiteSpace(service))
        {
            throw new ArgumentException("Name cannot be empty");
        }
        if (price < 0)
        { throw new ArgumentException("price cannot be negative"); }

        Service = service;
        Price = price;
    }


    public abstract decimal GetMonthlyCost();

    public void SetRenewalDate(DateTime date)
    {
        nextRenewalDate = date;
    }
    public string Cancel()
    {
        if (!isActive) return "Already cancelled.";
        isActive = false;
        return $"{Service} cancelled.";
    }
    public virtual string GetSummary()
    {
        string status = IsActive ? "Active" : "Cancelled";
        return $"{Service,-10} Rs.{GetMonthlyCost(),8:F2}/month  Renews: {NextRenewalDate:dd MMM yyyy}  [{status}]";
    }
}