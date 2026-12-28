interface IRenewable
{
    void Renew();
    int DaysUntilRenewable();
    decimal GetRenewalCost();
}