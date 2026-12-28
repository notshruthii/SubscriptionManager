using System;
using System.Collections.Generic;
using System.Linq;

class SubscriptionManager
{
    private readonly List<Subscription> _subscriptions = new List<Subscription>();
    private readonly Wallet _wallet;
    private const decimal SpendingLimit = 2000;
    public bool IsExpired => false;
    private readonly int billingDay = DateTime.Today.Day;

    protected void AdvanceRenewalDate(int months)
    {
        DateTime next = nextRenewalDate.AddMonths(months);
        int day = Math.Min(billingDay, DateTime.DaysInMonth(next.Year, next.Month));
        nextRenewalDate = new DateTime(next.Year, next.Month, day);
    }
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

    public void CancelByName(string name)
    {
        Subscription s = Find(name);
        if (s == null) Console.WriteLine("Not found.");
        else s.Cancel();
    }

    // ---------- Wallet-aware renewal ----------

    public void Renew(Subscription s)
    {
        if (s is not IRenewable r)
        {
            Console.WriteLine($"{s.Service} cannot be renewed.");
            return;
        }

        if (!s.IsActive)
        {
            Console.WriteLine("Cannot renew a cancelled subscription.");
            return;
        }

        decimal cost = r.GetRenewalCost();

        if (!_wallet.CanAfford(cost))
        {
            Console.WriteLine($"Insufficient balance. Need Rs.{cost:F2}, have Rs.{_wallet.Balance:F2}. Please add money.");
            return;
        }

        // Notify BEFORE renewing
        if (_wallet.WillBeLowAfter(cost))
        {
            decimal after = _wallet.Balance - cost;
            Console.WriteLine($"WARNING: balance will drop to Rs.{after:F2} (limit Rs.{_wallet.LowBalanceLimit:F2}).");
            Console.Write("Continue with renewal? (y/n): ");
            if (Console.ReadLine()?.Trim().ToLower() != "y")
            {
                Console.WriteLine("Renewal skipped.");
                return;
            }
        }

        _wallet.TryDeduct(cost);
        Console.WriteLine($"Rs.{cost:F2} deducted. Balance: Rs.{_wallet.Balance:F2}");
        r.Renew();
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
    public void WarnIfWalletShort(int days)
    {
        decimal due = GetUpcomingRenewals(days)
            .OfType<IRenewable>()
            .Sum(r => r.GetRenewalCost());

        if (due == 0) return;

        if (!_wallet.CanAfford(due))
            Console.WriteLine($"WARNING: Rs.{due:F2} due in {days} days but wallet has only Rs.{_wallet.Balance:F2}. Add Rs.{due - _wallet.Balance:F2}.");
        else if (_wallet.WillBeLowAfter(due))
            Console.WriteLine($"NOTICE: after Rs.{due:F2} in renewals, your balance will fall below Rs.{_wallet.LowBalanceLimit:F2}.");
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