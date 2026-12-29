using System;

class Program
{
    static SubscriptionManager manager = new SubscriptionManager(new Wallet(1000, 200));

    static void Main()
    {
        manager.Add(new MonthlySubscription("Netflix", 649));
        manager.Add(new YearlySubscription("Prime", 1499));
        manager.Add(new FreeTrial("Spotify", 30));

        while (true)
        {
            Console.WriteLine("\n===== SUBSCRIPTION MANAGER =====");
            Console.WriteLine("1. Add subscription");
            Console.WriteLine("2. Show all");
            Console.WriteLine("3. Upcoming renewals");
            Console.WriteLine("4. Renew");
            Console.WriteLine("5. Cancel");
            Console.WriteLine("6. Total spend");
            Console.WriteLine("7. Add money to wallet");
            Console.WriteLine("8. Wallet balance");
            Console.WriteLine("0. Exit");
            Console.Write("Choice: ");

            string? choice = Console.ReadLine();
            if (choice == null) return;

            switch (choice)
            {
                case "1": AddSubscription(); break;
                case "2": manager.PrintReport(); break;
                case "3": ShowUpcoming(); break;
                case "4": RenewSubscription(); break;
                case "5": CancelSubscription(); break;
                case "6": ShowTotal(); break;
                case "7": AddMoney(); break;
                case "8": Console.WriteLine($"Wallet: Rs.{manager.Wallet.Balance:F2}"); break;
                case "0": return;
                default: Console.WriteLine("Invalid choice."); break;
            }
        }
    }

    static void AddSubscription()
    {
        Console.WriteLine("Type: 1) Monthly  2) Yearly  3) Free trial");
        Console.Write("Type: ");
        string type = Console.ReadLine();

        Console.Write("Service name: ");
        string name = Console.ReadLine();

        try
        {
            if (type == "1" || type == "2")
            {
                Console.Write("Price: ");
                if (!decimal.TryParse(Console.ReadLine(), out decimal price))
                {
                    Console.WriteLine("Invalid price.");
                    return;
                }

                if (type == "1")
                { if (!manager.Add(new MonthlySubscription(name, price))) return; }
                else { if (!manager.Add(new YearlySubscription(name, price))) return; }
            }
            else if (type == "3")
            {
                Console.Write("Trial days: ");
                if (!int.TryParse(Console.ReadLine(), out int days))
                {
                    Console.WriteLine("Invalid number.");
                    return;
                }
                if (!manager.Add(new FreeTrial(name, days))) return;
            }
            else
            {
                Console.WriteLine("Invalid type.");
                return;
            }
            Console.WriteLine("Added.");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static void ShowUpcoming()
    {
        Console.Write("Within how many days? ");
        if (!int.TryParse(Console.ReadLine(), out int days))
        {
            Console.WriteLine("Invalid number.");
            return;
        }

        var list = manager.GetUpcomingRenewals(days);
        if (list.Count == 0)
        {
            Console.WriteLine("Nothing renewing in that period.");
            return;
        }

        foreach (Subscription s in list)
            Console.WriteLine($"{s.Service} on {s.NextRenewalDate:dd MMM yyyy}");

        Console.WriteLine(manager.WarnIfWalletShort(days));
    }

    static void RenewSubscription()
    {
        Console.Write("Service name: ");
        Subscription s = manager.Find(Console.ReadLine());

        if (s == null)
        {
            Console.WriteLine("Not found.");
            return;
        }

        if (s.IsActive && manager.WillBeLow(s))
        {
            Console.Write("Balance will be low. Continue? (y/n): ");
            if (Console.ReadLine() != "y") return;
        }
        Console.WriteLine(manager.Renew(s));
    }

    static void CancelSubscription()
    {
        Console.Write("Service name: ");
        Console.WriteLine(manager.CancelByName(Console.ReadLine()));
    }

    static void ShowTotal()
    {
        Console.WriteLine($"Total monthly spend: Rs.{manager.GetTotalMonthlySpend():F2}");

        Subscription top = manager.GetMostExpensive();
        if (top != null)
            Console.WriteLine($"Most expensive: {top.Service} (Rs.{top.GetMonthlyCost():F2}/month)");
    }

    static void AddMoney()
    {
        Console.Write("Amount: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal amt))
        {
            Console.WriteLine("Invalid amount.");
            return;
        }

        try
        {
            manager.Wallet.AddFunds(amt);
            Console.WriteLine($"Balance: Rs.{manager.Wallet.Balance:F2}");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }
}