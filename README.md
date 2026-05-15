# SnipURL — ASP.NET Core URL Shortener

> A production-grade URL shortener built to showcase full-stack ASP.NET Core 8 skills:
> **Clean Architecture · EF Core · Redis · JWT Auth · Razor Pages · Azure CI/CD**

---

## 📁 Project Structure

```
SnipURL/
├── src/
│   ├── SnipURL.Domain/           # Entities, Interfaces (no dependencies)
│   │   ├── Entities/
│   │   │   ├── ShortLink.cs
│   │   │   └── ClickEvent.cs
│   │   ├── Interfaces/
│   │   │   └── IRepositories.cs
│   │   └── Common/
│   │       └── BaseEntity.cs
│   │
│   ├── SnipURL.Application/      # Business logic, DTOs, Services
│   │   ├── Links/
│   │   │   ├── LinkService.cs    # Core business logic
│   │   │   └── DTOs/
│   │   ├── Auth/DTOs/
│   │   ├── Common/
│   │   │   └── ShortCodeGenerator.cs
│   │   ├── Interfaces/
│   │   │   └── IServices.cs      # ICacheService, ITokenService
│   │   └── DependencyInjection.cs
│   │
│   ├── SnipURL.Infrastructure/   # EF Core, Redis, JWT, Repositories
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs
│   │   │   ├── AppUser.cs
│   │   │   ├── Repositories/
│   │   │   └── Migrations/
│   │   ├── Cache/
│   │   │   └── RedisCacheService.cs
│   │   ├── Services/
│   │   │   └── JwtTokenService.cs
│   │   └── DependencyInjection.cs
│   │
│   └── SnipURL.WebAPI/           # Controllers, Razor Views, Middleware
│       ├── Controllers/
│       │   ├── AuthController.cs
│       │   ├── LinksController.cs
│       │   ├── RedirectController.cs
│       │   ├── DashboardController.cs
│       │   ├── HomeController.cs
│       │   └── AccountController.cs
│       ├── Middleware/
│       │   └── ExceptionHandlingMiddleware.cs
│       ├── Extensions/
│       │   ├── CurrentUserService.cs
│       │   └── DbSeeder.cs
│       ├── Views/
│       │   ├── Home/   (Index, Login, Register)
│       │   ├── Dashboard/
│       │   └── Shared/ (_Layout, Error)
│       ├── wwwroot/ (css, js)
│       ├── Program.cs
│       └── appsettings.json
│
├── tests/
│   └── SnipURL.UnitTests/
│       ├── Services/
│       │   ├── LinkServiceTests.cs   (Moq + xUnit)
│       │   └── ApiIntegrationTests.cs (WebApplicationFactory)
│       └── Helpers/
│           └── ShortCodeGeneratorTests.cs
│
├── .github/workflows/
│   └── ci-cd.yml                 # GitHub Actions → Azure
├── Dockerfile
├── docker-compose.yml
└── SnipURL.sln
```

---

## 🛠️ Tech Stack

| Layer | Technology |
|-------|-----------|
| Framework | ASP.NET Core 8 (MVC + Web API) |
| ORM | Entity Framework Core 8 + SQL Server |
| Caching | Redis (StackExchange.Redis) |
| Auth | ASP.NET Identity + JWT Bearer |
| Architecture | Clean Architecture (4-layer) |
| Validation | FluentValidation |
| Logging | Serilog (Console + File) |
| Testing | xUnit + Moq + FluentAssertions |
| Frontend | Razor Pages + Bootstrap 5 |
| Docs | Swagger / OpenAPI |
| CI/CD | GitHub Actions → Azure App Service |
| Container | Docker + Docker Compose |

---

## 🚀 Quick Start — Option A: Docker (Recommended)

**Prerequisites:** Docker Desktop installed

```bash
# 1. Clone the repository
git clone https://github.com/yourusername/SnipURL.git
cd SnipURL

# 2. Start all services (App + SQL Server + Redis)
docker-compose up --build

# 3. Open in browser
#    App:     http://localhost:5000
#    Swagger: http://localhost:5000/api-docs
```

That's it. The app auto-migrates the database and seeds the admin user.

---

## 🛠️ Quick Start — Option B: Local Development

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (LocalDB is fine — ships with Visual Studio)
- [Redis](https://redis.io/download) *(optional — app falls back to in-memory cache)*
- [Visual Studio 2022](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/) + C# Dev Kit

### Step 1 — Clone

```bash
git clone https://github.com/yourusername/SnipURL.git
cd SnipURL
```

### Step 2 — Configure `appsettings.Development.json`

Edit `src/SnipURL.WebAPI/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SnipUrlDb_Dev;Trusted_Connection=True;",
    "Redis": ""
  },
  "Jwt": {
    "Secret": "YourSuperSecretKey_AtLeast32Characters!",
    "Issuer": "SnipURL",
    "Audience": "SnipURL-Users",
    "ExpiryMinutes": "60"
  },
  "BaseUrl": "https://localhost:7001"
}
```

> ⚠️ **Leave `Redis` empty** to use in-memory cache (no Redis needed for dev).

### Step 3 — Restore packages

```bash
dotnet restore SnipURL.sln
```

### Step 4 — Apply EF Core migrations

```bash
# From the root of the project:
dotnet ef database update \
  --project src/SnipURL.Infrastructure \
  --startup-project src/SnipURL.WebAPI
```

This creates the database and all tables automatically.

### Step 5 — Run the app

```bash
dotnet run --project src/SnipURL.WebAPI
```

Or in Visual Studio: set `SnipURL.WebAPI` as startup project → **F5**.

### Step 6 — Open in browser

| URL | Description |
|-----|-------------|
| `https://localhost:7001` | Home page |
| `https://localhost:7001/dashboard` | Dashboard (login required) |
| `https://localhost:7001/api-docs` | Swagger UI |
| `https://localhost:7001/account/login` | Login |
| `https://localhost:7001/account/register` | Register |

**Default admin credentials (seeded automatically):**
- Email: `admin@snipurl.io`
- Password: `Admin@123!`

---

## 🧪 Running Tests

```bash
# All tests
dotnet test SnipURL.sln

# With coverage report
dotnet test SnipURL.sln \
  --collect:"XPlat Code Coverage" \
  --results-directory ./coverage

# Specific test project only
dotnet test tests/SnipURL.UnitTests/SnipURL.UnitTests.csproj --verbosity normal
```

Test categories included:
- `ShortCodeGeneratorTests` — Unit tests for Base62 code generation
- `LinkServiceTests` — Full service tests with Moq (12 tests)
- `ApiIntegrationTests` — End-to-end API tests with in-memory DB

---

## 🌐 REST API Reference

All API endpoints are available at `/api/...` and documented at `/api-docs`.

### Auth

| Method | Endpoint | Body | Auth |
|--------|----------|------|------|
| POST | `/api/auth/register` | `{email, password, fullName}` | — |
| POST | `/api/auth/login` | `{email, password}` | — |
| POST | `/api/auth/refresh` | `{refreshToken}` | — |
| POST | `/api/auth/logout` | — | JWT |

### Links

| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| POST | `/api/links` | Shorten a URL | ✅ |
| GET | `/api/links` | Get all my links (paginated) | ✅ |
| GET | `/api/links/{id}/stats` | Analytics for a link | ✅ |
| PUT | `/api/links/{id}` | Update title / expiry | ✅ |
| DELETE | `/api/links/{id}` | Soft delete a link | ✅ |
| GET | `/{code}` | Redirect (public) | — |

### Example — Shorten a URL

```bash
curl -X POST https://localhost:7001/api/links \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"originalUrl":"https://very-long-url.com/path?q=value","title":"My Link"}'
```

**Response:**
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "code": "aB3xY9z",
  "originalUrl": "https://very-long-url.com/path?q=value",
  "shortUrl": "https://localhost:7001/aB3xY9z",
  "title": "My Link",
  "createdAt": "2024-01-15T10:30:00Z",
  "expiresAt": null,
  "isActive": true,
  "totalClicks": 0
}
```

---

## ☁️ Azure Deployment

### Step 1 — Create Azure resources

```bash
# Login
az login

# Create resource group
az group create --name snipurl-rg --location eastus

# Create App Service Plan
az appservice plan create \
  --name snipurl-plan \
  --resource-group snipurl-rg \
  --sku B1 \
  --is-linux

# Create Web App
az webapp create \
  --name snipurl-app \
  --resource-group snipurl-rg \
  --plan snipurl-plan \
  --runtime "DOTNETCORE:8.0"

# Create Azure SQL
az sql server create \
  --name snipurl-sql \
  --resource-group snipurl-rg \
  --location eastus \
  --admin-user sqladmin \
  --admin-password "YourStrong@Password1"

az sql db create \
  --resource-group snipurl-rg \
  --server snipurl-sql \
  --name SnipUrlDb \
  --service-objective S1

# Create Azure Cache for Redis
az redis create \
  --name snipurl-redis \
  --resource-group snipurl-rg \
  --location eastus \
  --sku Basic \
  --vm-size c0
```

### Step 2 — Configure App Settings

```bash
az webapp config appsettings set \
  --name snipurl-app \
  --resource-group snipurl-rg \
  --settings \
    "ConnectionStrings__DefaultConnection=<your-sql-connection-string>" \
    "ConnectionStrings__Redis=<your-redis-connection-string>" \
    "Jwt__Secret=<your-strong-secret-32-chars>" \
    "Jwt__Issuer=SnipURL" \
    "Jwt__Audience=SnipURL-Users" \
    "BaseUrl=https://snipurl-app.azurewebsites.net"
```

### Step 3 — Set up GitHub Actions Secret

1. Download publish profile from Azure Portal (App Service → Get Publish Profile)
2. In GitHub repo: **Settings → Secrets → New secret**
   - Name: `AZURE_WEBAPP_PUBLISH_PROFILE`
   - Value: paste the publish profile XML

### Step 4 — Push to main

```bash
git push origin main
```

GitHub Actions automatically: builds → tests → deploys to Azure. ✅

---

## 🔑 Key Technical Decisions

### Why Clean Architecture?
Each layer has a single responsibility. Domain has no dependencies — it's pure C#. This makes unit testing trivial since you can mock everything at the Application layer boundary.

### Why Redis cache-aside on redirects?
The redirect endpoint (`GET /{code}`) is the highest-traffic path. Reading from Redis takes ~0.5ms vs ~10ms from SQL Server. Cache is populated on first hit and invalidated on update/delete.

### Why JWT in HttpOnly cookie for Razor Pages?
Storing JWT in `localStorage` is vulnerable to XSS. An `HttpOnly` cookie is inaccessible to JavaScript. The `JwtBearerEvents.OnMessageReceived` hook reads it transparently.

### Why FluentValidation?
Keeps validation logic out of controllers. Validators are reusable, testable classes. `ShortenLinkCommand` validates the URL format and alias constraints in one place.

### Why soft delete on links?
Analytics data (`ClickEvents`) references `ShortLinks`. Hard deleting a link would cascade-delete valuable analytics. Soft delete (`IsActive = false`) preserves the data.

---

## 📊 Skills Demonstrated

| Skill | Where |
|-------|-------|
| ASP.NET Core 8 Web API | `LinksController`, `AuthController` |
| ASP.NET Core MVC + Razor Pages | `HomeController`, `DashboardController`, Views |
| Clean Architecture | 4-project layer separation |
| Entity Framework Core | `AppDbContext`, Migrations, Repositories |
| Repository Pattern | `ILinkRepository`, `IClickRepository` |
| JWT Authentication | `JwtTokenService`, `AuthController` |
| ASP.NET Identity | `AppUser`, Role seeding |
| Redis Distributed Cache | `RedisCacheService`, cache-aside pattern |
| Rate Limiting | ASP.NET Core Rate Limiter middleware |
| Global Error Handling | `ExceptionHandlingMiddleware` |
| Serilog Logging | Structured logging to console + file |
| xUnit + Moq | Unit + Integration tests |
| Swagger / OpenAPI | JWT-enabled Swagger UI |
| Docker + Docker Compose | Multi-service containerization |
| GitHub Actions | CI/CD pipeline to Azure App Service |
| Azure | App Service, SQL, Redis |
