# Contributing to SmartGear Online

Thanks for your interest in contributing! This project is an ASP.NET Core 8 MVC
e-commerce platform developed as part of the Full Stack Web & Software
Development programme at the Academic Institute of Excellence (AIE).

## Getting started

1. **Clone the repo**
   ```bash
   git clone https://github.com/Ang3loSP/SmartGear-Online.git
   cd SmartGear-Online
   ```

2. **Configure the database** — update `appsettings.json` with your SQL Server
   connection string, or rely on the LocalDB default for local development.

3. **Set required secrets** (never commit them):
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "SeedAdmin:Password" "YourStrongPassword!"
   dotnet user-secrets set "Email:Host" "smtp.example.com"
   dotnet user-secrets set "Email:UserName" "you@example.com"
   dotnet user-secrets set "Email:Password" "your-smtp-password"
   ```

4. **Apply migrations**
   ```bash
   dotnet ef database update
   ```
   (The app also applies pending migrations automatically on startup when
   `Database:AutoMigrate` is `true`.)

5. **Run**
   ```bash
   dotnet run
   ```
   Navigate to `https://localhost:{port}`.

## Frontend assets

CSS is compiled from SASS via Gulp. Install Node dependencies and build:

```bash
npm install
npm run build   # gulp build
npm run dev     # gulp watch (browser-sync)
```

> Note: the SASS pipeline is partially incomplete — only 2 of 14 SCSS partials
> exist on disk (`site.css` is hand-maintained). See `PHASE1_AUDIT.md`.

## Making changes

- Follow the existing layered structure: MVC controllers → service layer →
  repository layer → EF Core.
- Keep namespaces under `SmartGear_Online.*`.
- All state-changing POSTs must include CSRF anti-forgery protection.
- Do not hardcode secrets — use `appsettings.json` for non-secret config and
  .NET user-secrets (local) / Azure App Service settings (production) for secrets.
- New behavior should be covered by xUnit tests in `SmartGearOnline.Tests`.
- Run the build with warnings as errors before submitting:
  ```bash
  dotnet build "SmartGear Online.sln" -c Release /p:TreatWarningsAsErrors=true
  dotnet test "SmartGear Online.sln" -c Release
  ```

## Pull requests

1. Fork the repo and create a feature branch from `master`.
2. Make your changes, add/update tests, and keep the build clean.
3. Open a pull request against `master` with a clear description.

## Code of conduct

Please be respectful and constructive in issues, pull requests, and discussions.
