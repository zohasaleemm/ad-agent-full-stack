# Ad-Agent Campaign Manager — Backend (Deliverable 3)

Full Stack Web Development Lab (CS-301L), Air University Islamabad — Fall 2026
Group: Eeman Gulraiz (230909), Iman Khan (230971), Zoha Saleem (230963), Warisha Abid (233024)

ASP.NET Core 8 backend built from the Deliverable 2 design: **ASP.NET Core MVC controllers · Entity Framework Core (Code First) · Microsoft SQL Server · ASP.NET Core Identity (User/Admin roles) · Google Maps location storage · Swagger UI**.

## How to run

1. Install **Visual Studio 2022** (ASP.NET and web development workload, which includes **.NET 8 SDK** and **SQL Server LocalDB**).
2. Open `AdAgent.csproj` in Visual Studio (or run `dotnet run` in this folder).
3. Press **F5**. On first run the app **creates the `AdAgentDb` database automatically** and seeds:
   - Roles: `Admin`, `User`
   - Admin: `admin@adagent.com` / `Admin@123`
   - Demo user: `user@adagent.com` / `User@123` (has one sample campaign)
   - Platforms (Facebook, Instagram, WhatsApp, TikTok, LinkedIn), Categories, 3 Locations
4. Swagger opens at `https://localhost:7070/swagger`. Call `POST /api/account/login` first; the auth cookie is then sent with every other request.

Using full SQL Server instead of LocalDB: change `ConnectionStrings:DefaultConnection` in `appsettings.json`, e.g.
`Server=.\SQLEXPRESS;Database=AdAgentDb;Trusted_Connection=True;TrustServerCertificate=True`

Optional (EF migrations instead of auto-create):
```
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet ef database update
```
Once a migration exists the app uses `Migrate()` automatically. If the database was already auto-created, drop it first (`dotnet ef database drop`).

Google Maps: put your key in `GoogleMaps:ApiKey`. The frontend gets it from `GET /api/locations/maps-config`, shows the map, and sends `LocationName`, `City`, `Latitude`, `Longitude` with the campaign form.

## Project structure (matches the D2 package diagram)

```
Models/        ApplicationUser, Campaign, CampaignVariant, Content, VisualAd, Review,
               PromotionalMessage, Location, Platform, Category, Roles
Data/          ApplicationDbContext (IdentityDbContext), DbSeeder
ViewModels/    Register/Login/Profile, CampaignViewModel, VisualAdViewModel, Admin, Dashboard
Controllers/   12 controllers + AppControllerBase (owner check) + FileStorage (image uploads)
wwwroot/       uploads/ads (visual ad images); put the HTML/CSS/JS frontend here
```

## Database (Table 22/23 of D2)

| Table | Key relationships |
|---|---|
| AspNetUsers / AspNetRoles / AspNetUserRoles | Identity; User 1–* Campaign (cascade) |
| Campaigns | FK CategoryId (restrict), LocationId nullable (set null), UserId |
| CampaignVariants | FK CampaignId (cascade) |
| Contents | FK VariantId (cascade), PlatformId (restrict) |
| VisualAds | FK CampaignId (cascade, file deleted by controller) |
| Reviews | FK CampaignId (cascade) |
| PromotionalMessages | FK CampaignId (cascade), PlatformId (restrict) |
| Locations, Platforms, Categories | lookup tables |

## API endpoints (10 CRUD entities)

| Controller | Endpoints | Access (D2 Table 24) |
|---|---|---|
| Account | `POST register`, `POST login`, `POST logout`, `GET/PUT profile`, `POST change-password` | Anonymous / Authorized |
| Campaigns | `GET ?search&status&categoryId`, `GET {id}` (with variants, ads, reviews, messages), `POST`, `PUT {id}`, `DELETE {id}` | Owner or Admin |
| CampaignVariants | `GET ?campaignId`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}` | Owner or Admin |
| Contents | `GET ?variantId&platformId`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}` | Owner or Admin |
| VisualAds | `GET ?campaignId`, `GET {id}`, `POST` (multipart image), `PUT {id}`, `DELETE {id}` | Owner or Admin |
| Locations | `GET ?city`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}`, `GET maps-config` | Any logged-in user |
| PromotionalMessages | `GET ?campaignId&platformId`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}` | Owner or Admin |
| Reviews | `GET ?campaignId&minRating`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}` | Owner or Admin |
| Platforms | `GET`, `GET {id}` (all users); `POST/PUT/DELETE` | Admin for writes |
| Categories | `GET`, `GET {id}` (all users); `POST/PUT/DELETE` | Admin for writes |
| Admin | `GET/POST users`, `GET/PUT/DELETE users/{id}`, `GET records` | Admin only |
| Dashboard | `GET` — totals, status, category, platform and city distribution, recent campaigns | Own data / Admin all |

All routes are prefixed with `/api/<controller>` (e.g. `/api/campaigns`). Errors return `400` (validation), `401` (not logged in), `403` (wrong role), `404` (not found or not yours), `409` (duplicate / record in use).

Calling from the frontend (JavaScript):
```js
await fetch("https://localhost:7070/api/account/login", {
  method: "POST", credentials: "include",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify({ email: "user@adagent.com", password: "User@123" })
});
const campaigns = await (await fetch("https://localhost:7070/api/campaigns", { credentials: "include" })).json();
```
Simplest option: copy the frontend into `wwwroot/` so it runs on the same address as the API.

## Module ownership

| Member | Modules |
|---|---|
| Eeman Gulraiz | Authentication (Account), Campaigns, Locations + Google Maps |
| Iman Khan | Campaign Variants, Marketing Contents, Platforms |
| Zoha Saleem | Analytics Dashboard, Promotional Messages, Admin Panel, Visual Ads |
| Warisha Abid | Categories, Reviews, testing & documentation |

The full task breakdown is in `Jira_Tasks_Import.csv` (Jira → Settings → System → External System Import → CSV).
