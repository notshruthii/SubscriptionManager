class Wallet
{
    public decimal Balance { get; private set; }
    public decimal LowBalanceLimit { get; }

    public Wallet(decimal initialBalance = 0, decimal lowBalanceLimit = 200)
    {
        if (initialBalance < 0 || lowBalanceLimit < 0)
            throw new ArgumentException("Amounts cannot be negative");
        Balance = initialBalance;
        LowBalanceLimit = lowBalanceLimit;
    }

    public void AddFunds(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive");
        Balance += amount;
    }

    public bool CanAfford(decimal amount) => Balance >= amount;

    public bool WillBeLowAfter(decimal amount) => Balance - amount < LowBalanceLimit;

    public bool TryDeduct(decimal amount)
    {
        if (!CanAfford(amount)) return false;
        Balance -= amount;
        return true;
    }
}