# Wooden Consulting Newsletter Management System

A React + ASP.NET Core 10 Web API + SQL Server starter application with C# events and a background delivery queue.

## Architecture
- `client/`: React + Vite admin interface.
- `server/WoodenNewsletter.Api/`: ASP.NET Core Web API, EF Core, SQL Server, newsletter domain services, event publisher, and background worker.
- `database/schema.sql`: SQL Server schema (EF Core migrations are the preferred schema-management mechanism once configured).

## Requirements
- .NET 10 SDK
- Node.js 20.19+ or 22.12+
- SQL Server 2022 / Azure SQL / SQL Server LocalDB
- Optional: an SMTP provider for real email delivery (not configured in this starter)

## Run the API
1. Create a SQL Server database named `WoodenNewsletter`.
2. Update the connection string in `server/WoodenNewsletter.Api/appsettings.Development.json`.
3. From `server/WoodenNewsletter.Api` run:
   ```bash
   dotnet restore
   dotnet tool install --global dotnet-ef
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   dotnet run
   ```
4. Open the Swagger URL printed by the API (usually `https://localhost:7xxx/swagger`).

The API uses EF Core migrations. Create the initial migration and update the database before starting the API.

## Run the React client
```bash
cd client
npm install
npm run dev
```
The Vite dev server proxies `/api` to `https://localhost:7001`. If your API uses a different port, update `client/vite.config.js`.

## Demo workflow
1. Add a subscriber from the Subscribers panel.
2. Create a newsletter in the Newsletters panel.
3. Publish it.
4. The `NewsletterPublished` C# event is raised. The event handler writes a delivery job to a bounded in-memory channel.
5. `DeliveryWorker` processes queued jobs and records a delivery status.

The included delivery sender is a development placeholder: it records a simulated delivery. It does **not** send real email. Plug an SMTP or transactional email provider into `IEmailSender` before production use.

## Important production work
- Add ASP.NET Core Identity / secure admin authentication and role-based authorization.
- Add double opt-in, consent timestamp/source, unsubscribe tokens and a public unsubscribe endpoint.
- Use a durable queue (Azure Service Bus, RabbitMQ, or SQL-backed outbox) rather than the in-memory channel; the in-memory queue loses pending jobs on restart.
- Add retry/backoff, bounce/complaint processing, rate limits, provider webhooks, and idempotency.
- Use a transactional outbox so publishing and enqueueing cannot become inconsistent.
- Add HTML sanitization, template rendering, preview tests, and accessibility checks.
- Configure secrets through user-secrets or environment variables; never commit credentials.
- Follow applicable email/privacy laws and send only to opted-in recipients.

## API endpoints
- `GET /api/subscribers`
- `POST /api/subscribers`
- `PATCH /api/subscribers/{id}/status`
- `GET /api/newsletters`
- `POST /api/newsletters`
- `PUT /api/newsletters/{id}`
- `POST /api/newsletters/{id}/publish`
- `GET /api/dashboard`
