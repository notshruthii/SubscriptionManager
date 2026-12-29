# Subscription Manager

A web app for tracking subscriptions such as Netflix, Prime and Spotify, with a built-in wallet for renewals. Built with C#, ASP.NET Core and PostgreSQL.

## Features

- Register and log in, with each user seeing only their own data
- Add monthly, yearly and free trial subscriptions
- Renew or cancel subscriptions
- Add money to a wallet, which is charged on renewal
- Low balance notice before a renewal takes the wallet below Rs. 200
- Total monthly spend and most expensive subscription

## Tech stack

- **Backend:** C# (.NET 10), ASP.NET Core Minimal APIs
- **Database:** PostgreSQL with Npgsql
- **Frontend:** HTML, CSS and JavaScript
- **Authentication:** cookie-based, with PBKDF2 password hashing

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/)

### Setup

1. Clone the repository.

   ```bash
   git clone https://github.com/notshruthii/SubscriptionManager.git
   cd SubscriptionManager
   ```

2. Create the database.

   ```bash
   psql -U postgres -c "CREATE DATABASE subscription_app;"
   ```

3. Set the connection string.

   PowerShell:

   ```powershell
   $env:SUBSCRIPTION_DB="Host=localhost;Port=5432;Database=subscription_app;Username=postgres;Password=yourpassword"
   ```

   macOS / Linux:

   ```bash
   export SUBSCRIPTION_DB="Host=localhost;Port=5432;Database=subscription_app;Username=postgres;Password=yourpassword"
   ```

4. Run the app.

   ```bash
   dotnet run
   ```

5. Open the URL shown in the terminal. The tables are created automatically on startup.

## API

| Method | Endpoint             | Description                          | Login required |
| ------ | -------------------- | ------------------------------------ | -------------- |
| POST   | `/api/register`      | Create an account                    | No             |
| POST   | `/api/login`         | Log in                               | No             |
| POST   | `/api/logout`        | Log out                              | No             |
| GET    | `/api/me`            | Get wallet, totals and subscriptions | Yes            |
| POST   | `/api/subscriptions` | Add a subscription                   | Yes            |
| POST   | `/api/renew`         | Renew a subscription                 | Yes            |
| POST   | `/api/cancel`        | Cancel a subscription                | Yes            |
| POST   | `/api/wallet`        | Add money to the wallet              | Yes            |

## Project structure

```
├── Interfaces/     IRenewable
├── Models/         Subscription and its monthly, yearly and free trial types
├── Services/       Business logic and database access
├── wwwroot/        Frontend
├── Program.cs      Startup and API endpoints
└── Wallet.cs       Wallet balance rules
```
