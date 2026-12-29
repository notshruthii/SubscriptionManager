using System.Security.Cryptography;
using Npgsql;

class Database
{
    private readonly NpgsqlDataSource _db;

    public Database(string connectionString) => _db = NpgsqlDataSource.Create(connectionString);

    public void CreateTables() => Run(@"
        CREATE TABLE IF NOT EXISTS users (
            id SERIAL PRIMARY KEY,
            username TEXT NOT NULL,
            password_hash TEXT NOT NULL,
            balance NUMERIC NOT NULL DEFAULT 0
        );
        CREATE UNIQUE INDEX IF NOT EXISTS users_name ON users (lower(username));
        CREATE TABLE IF NOT EXISTS subscriptions (
            id SERIAL PRIMARY KEY,
            user_id INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
            type TEXT NOT NULL,
            service TEXT NOT NULL,
            price NUMERIC NOT NULL,
            next_renewal DATE NOT NULL,
            billing_day INT NOT NULL,
            is_active BOOLEAN NOT NULL,
            trial_days INT NOT NULL
        );");

    private void Run(string sql)
    {
        using var cmd = _db.CreateCommand(sql);
        cmd.ExecuteNonQuery();
    }

    // ---------- Accounts ----------

    private static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);

    // Returns the new user's id, or null if the username is taken
    public int? Register(string username, string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        string stored = Convert.ToBase64String(salt) + ":" +
                        Convert.ToBase64String(Hash(password, salt));

        using var cmd = _db.CreateCommand(
            "INSERT INTO users (username, password_hash) VALUES (@u, @p) " +
            "ON CONFLICT DO NOTHING RETURNING id");
        cmd.Parameters.AddWithValue("u", username);
        cmd.Parameters.AddWithValue("p", stored);
        return (int?)cmd.ExecuteScalar();
    }

    // Returns the user's id, or null if the details are wrong
    public int? Login(string username, string password)
    {
        using var cmd = _db.CreateCommand(
            "SELECT id, password_hash FROM users WHERE lower(username) = lower(@u)");
        cmd.Parameters.AddWithValue("u", username);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;

        string[] parts = r.GetString(1).Split(':');
        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] expected = Convert.FromBase64String(parts[1]);
        return CryptographicOperations.FixedTimeEquals(Hash(password, salt), expected)
            ? r.GetInt32(0) : null;
    }

    // ---------- User data ----------

    public SubscriptionManager Load(int userId)
    {
        using var w = _db.CreateCommand("SELECT balance FROM users WHERE id = @id");
        w.Parameters.AddWithValue("id", userId);
        var manager = new SubscriptionManager(new Wallet((decimal)w.ExecuteScalar()!, 200));

        using var cmd = _db.CreateCommand(
            "SELECT type, service, price, next_renewal, billing_day, is_active, trial_days " +
            "FROM subscriptions WHERE user_id = @id ORDER BY id");
        cmd.Parameters.AddWithValue("id", userId);
        using var r = cmd.ExecuteReader();

        while (r.Read())
        {
            string name = r.GetString(1);
            decimal price = r.GetDecimal(2);
            Subscription s = r.GetString(0) switch
            {
                nameof(MonthlySubscription) => new MonthlySubscription(name, price),
                nameof(YearlySubscription) => new YearlySubscription(name, price),
                _ => new FreeTrial(name, r.GetInt32(6))
            };
            s.Restore(r.GetFieldValue<DateOnly>(3).ToDateTime(TimeOnly.MinValue),
                      r.GetInt32(4), r.GetBoolean(5));
            manager.Add(s);
        }
        return manager;
    }

    public void Save(int userId, SubscriptionManager manager)
    {
        using var con = _db.OpenConnection();
        using var tx = con.BeginTransaction();   // all or nothing

        using (var cmd = new NpgsqlCommand(
            "UPDATE users SET balance = @b WHERE id = @id; " +
            "DELETE FROM subscriptions WHERE user_id = @id;", con, tx))
        {
            cmd.Parameters.AddWithValue("b", manager.Wallet.Balance);
            cmd.Parameters.AddWithValue("id", userId);
            cmd.ExecuteNonQuery();
        }

        foreach (Subscription s in manager.All)
        {
            using var cmd = new NpgsqlCommand(
                "INSERT INTO subscriptions (user_id, type, service, price, next_renewal, " +
                "billing_day, is_active, trial_days) VALUES (@u,@t,@s,@p,@n,@d,@a,@td)", con, tx);
            cmd.Parameters.AddWithValue("u", userId);
            cmd.Parameters.AddWithValue("t", s.GetType().Name);
            cmd.Parameters.AddWithValue("s", s.Service);
            cmd.Parameters.AddWithValue("p", s.Price);
            cmd.Parameters.AddWithValue("n", DateOnly.FromDateTime(s.NextRenewalDate));
            cmd.Parameters.AddWithValue("d", s.BillingDay);
            cmd.Parameters.AddWithValue("a", s.IsActive);
            cmd.Parameters.AddWithValue("td", s is FreeTrial f ? f.TrialDays : 0);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }
}