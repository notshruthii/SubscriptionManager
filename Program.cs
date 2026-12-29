using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var connection = Environment.GetEnvironmentVariable("SUBSCRIPTION_DB");
if (connection == null) { Console.WriteLine("Set SUBSCRIPTION_DB first."); return; }

var db = new Database(connection);
db.CreateTables();

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.SameSite = SameSiteMode.Strict;
        // answer 401 instead of redirecting to a login page that doesn't exist
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseDefaultFiles();   // serves wwwroot/index.html
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// ---------- Accounts ----------

app.MapPost("/api/register", async (Credentials c, HttpContext http) =>
{
    string name = (c.Username ?? "").Trim();
    if (name.Length < 3) return Fail("Username needs at least 3 characters.");
    if ((c.Password ?? "").Length < 8) return Fail("Password needs at least 8 characters.");

    int? id = db.Register(name, c.Password!);
    if (id == null) return Fail("That username is taken.");
    await SignIn(http, id.Value, name);
    return Results.Ok();
});

app.MapPost("/api/login", async (Credentials c, HttpContext http) =>
{
    string name = (c.Username ?? "").Trim();
    int? id = db.Login(name, c.Password ?? "");
    if (id == null) return Fail("Wrong username or password.");
    await SignIn(http, id.Value, name);
    return Results.Ok();
});

app.MapPost("/api/logout", async (HttpContext http) =>
{
    await http.SignOutAsync();
    return Results.Ok();
});

// ---------- Subscriptions and wallet (login required) ----------

var api = app.MapGroup("/api").RequireAuthorization();

// One change at a time per user, so two quick clicks cannot overwrite each other
var locks = new ConcurrentDictionary<int, object>();

IResult Change(ClaimsPrincipal user, Func<SubscriptionManager, IResult> action)
{
    int id = UserId(user);
    lock (locks.GetOrAdd(id, _ => new object()))
    {
        var manager = db.Load(id);
        try
        {
            IResult result = action(manager);
            db.Save(id, manager);
            return result;
        }
        catch (ArgumentException ex) { return Fail(ex.Message); }
    }
}

api.MapGet("/me", (ClaimsPrincipal user) =>
{
    var m = db.Load(UserId(user));
    var top = m.GetMostExpensive();
    return Results.Ok(new
    {
        username = user.Identity!.Name,
        balance = m.Wallet.Balance,
        lowLimit = m.Wallet.LowBalanceLimit,
        totalMonthly = m.GetTotalMonthlySpend(),
        mostExpensive = top?.Service,
        subscriptions = m.All.Select(s => new
        {
            name = s.Service,
            type = s is MonthlySubscription ? "Monthly" : s is YearlySubscription ? "Yearly" : "Free trial",
            price = s.Price,
            date = s.NextRenewalDate.ToString("yyyy-MM-dd"),
            daysLeft = (s.NextRenewalDate - DateTime.Today).Days,
            active = s.IsActive,
            expired = s.IsExpired,
            renewable = s.IsActive && s is IRenewable,
            willBeLow = m.WillBeLow(s)
        })
    });
});

api.MapPost("/subscriptions", (NewSubscription n, ClaimsPrincipal user) => Change(user, m =>
{
    string name = (n.Name ?? "").Trim();
    Subscription s = n.Type switch
    {
        "monthly" => new MonthlySubscription(name, n.Price),
        "yearly" => new YearlySubscription(name, n.Price),
        "trial" => new FreeTrial(name, n.TrialDays),
        _ => throw new ArgumentException("Choose a type.")
    };
    return m.Add(s) ? Results.Ok() : Fail($"{name} already exists.");
}));

api.MapPost("/renew", (ServiceName n, ClaimsPrincipal user) => Change(user, m =>
{
    var s = m.Find(n.Name);
    if (s == null) return Fail("Not found.");
    string message = m.Renew(s);
    return message == "Renewed." ? Results.Ok() : Fail(message);
}));

api.MapPost("/cancel", (ServiceName n, ClaimsPrincipal user) => Change(user, m =>
{
    m.CancelByName(n.Name);
    return Results.Ok();
}));

api.MapPost("/wallet", (Money money, ClaimsPrincipal user) => Change(user, m =>
{
    m.Wallet.AddFunds(money.Amount);
    return Results.Ok();
}));

app.Run();

static int UserId(ClaimsPrincipal user) =>
    int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

static IResult Fail(string message) => Results.BadRequest(new { error = message });

static Task SignIn(HttpContext http, int id, string name)
{
    var identity = new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Name, name)
    }, CookieAuthenticationDefaults.AuthenticationScheme);
    return http.SignInAsync(new ClaimsPrincipal(identity));
}

record Credentials(string? Username, string? Password);
record NewSubscription(string? Type, string? Name, decimal Price, int TrialDays);
record ServiceName(string Name);
record Money(decimal Amount);