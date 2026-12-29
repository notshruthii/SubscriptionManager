using System;
using System.Collections.Generic;
using System.Linq;

class SubscriptionManager
{
    public IReadOnlyList<Subscription> All => _subscriptions;
    private readonly List<Subscription> _subscriptions = new List<Subscription>();
    private readonly Wallet _wallet;
    private const decimal SpendingLimit = 2000;


    public SubscriptionManager(Wallet wallet)
    {
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
    }

    public Wallet Wallet => _wallet;

    // ---------- Basic operations ----------

    public bool Add(Subscription s)
    {
        Subscription? existing = Find(s.Service);
        if (existing != null)
        {
            if (existing.IsActive && !existing.IsExpired)
            {
                Console.WriteLine($"{s.Service} already exists.");
                return false;
            }
            _subscriptions.Remove(existing);
        }
        _subscriptions.Add(s);
        return true;
    }

    public Subscription Find(string name)
    {
        return _subscriptions.FirstOrDefault(x =>
            x.Service.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public string CancelByName(string name)
    {
        Subscription s = Find(name);
        if (s == null) return "Not found.";
        return s.Cancel();
    }

    // ---------- Wallet-aware renewal ----------

    public bool WillBeLow(Subscription s)
    {
        if (s is IRenewable r)
        {
            decimal cost = r.GetRenewalCost();
            return _wallet.CanAfford(cost) && _wallet.WillBeLowAfter(cost);
        }
        return false;
    }

    public string Renew(Subscription s)
    {
        if (s is not IRenewable r) return "This cannot be renewed.";
        if (!s.IsActive) return "This subscription is cancelled.";
        if (!_wallet.TryDeduct(r.GetRenewalCost())) return "Not enough money.";

        r.Renew();
        return "Renewed.";
    }

    // Optional: renews everything that is due. Call at startup or on each menu loop.
    public void ProcessDueRenewals()
    {
        var due = _subscriptions
            .Where(s => s.IsActive && s is IRenewable r && r.DaysUntilRenewable() <= 0)
            .ToList();

        foreach (Subscription s in due)
            Renew(s);
    }

    // Call after listing upcoming renewals
    public string WarnIfWalletShort(int days)
    {
        decimal due = GetUpcomingRenewals(days)
            .OfType<IRenewable>()
            .Sum(r => r.GetRenewalCost());

        if (due == 0) return "";
        if (!_wallet.CanAfford(due)) return "Warning: not enough money for upcoming renewals.";
        if (_wallet.WillBeLowAfter(due)) return "Notice: your balance will be low.";
        return "";
    }

    // ---------- Queries ----------

    public decimal GetTotalMonthlySpend()
    {
        return _subscriptions.Where(s => s.IsActive).Sum(s => s.GetMonthlyCost());
    }

    public List<Subscription> GetUpcomingRenewals(int days)
    {
        return _subscriptions
            .Where(s => s.IsActive && s is IRenewable r && r.DaysUntilRenewable() <= days)
            .OrderBy(s => s.NextRenewalDate)
            .ToList();
    }

    public Subscription GetMostExpensive()
    {
        return _subscriptions
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.GetMonthlyCost())
            .FirstOrDefault();
    }

    // ---------- Report ----------

    public void PrintReport()
    {
        Console.WriteLine("--- All subscriptions ---");
        foreach (Subscription s in _subscriptions)
            Console.WriteLine(s.GetSummary());

        decimal total = GetTotalMonthlySpend();
        Console.WriteLine($"\nTotal monthly spend: Rs.{total:F2}");
        Console.WriteLine($"Wallet balance: Rs.{_wallet.Balance:F2}");

        if (total > SpendingLimit)
            Console.WriteLine($"WARNING: over your limit of Rs.{SpendingLimit}!");
    }
}