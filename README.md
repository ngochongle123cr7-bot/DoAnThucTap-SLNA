# DoAnSLNA

## Local setup

Configure the SQL Server connection string and optional seed-user passwords with .NET User Secrets so local values are not committed:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=SLNA_FC_DB;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "SeedUsers:AdminPassword" "<choose-a-strong-password>"
dotnet user-secrets set "SeedUsers:FanPassword" "<choose-a-strong-password>"
```

The application creates the `admin` and `slna_fan` sample accounts only when their corresponding password is configured and the account does not already exist. Set secrets from the project directory.
