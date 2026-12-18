# Identity & Access (Member 1): setup

The connection string moved from appsettings.json to User Secrets, so every developer runs this once:

```bash
cd Souqly.Presentation
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=SouqlyDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Seed:AdminEmail" "admin@souqly.local"
dotnet user-secrets set "Seed:AdminPassword" "ChooseYourOwn123"
cd ..
```

Initial migration (run once, after all modules' entities are merged, and commit it):

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate -p Souqly.DataAccess -s Souqly.Presentation
dotnet ef database update -p Souqly.DataAccess -s Souqly.Presentation
dotnet test
```

Optional settings: `Smtp:Host/Port/User/Password/From` (without them, the reset link is shown on screen in Development only),
`App:PublicBaseUrl` (set it in production), `Identity:RequireConfirmedEmail`.

## For the other modules

- Roles: use `AppRoles` (`Souqly.Domain.Constants`).
- Checkout: `IAddressService.GetDefaultAsync` / `GetAsync`, and `ISellerCoverageService.IsGovernorateCoveredAsync(storefrontId, governorateId)`.
- Catalog: public listings should exclude sellers whose `ApplicationUser.IsSuspended` is true.
- Hubs: governorates 5-27 are now seeded but have no hub assignment or transit days yet (SRS 3.11 gives the mapping),
  and the hub dropdown in Admin/Hubs lists only the first four. Add `/error` to the allowed paths in `HubScopeMiddleware`
  so hub staff see the error pages.
