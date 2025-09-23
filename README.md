# Fraud Rule Engine API

## ?? How to Run the Application

### Using Docker (Recommended)
```bash
# Start all services (API + PostgreSQL)
docker-compose up -d

# Stop services
docker-compose down
```

### Local Development
```bash
# Start PostgreSQL container only
docker-compose up postgres -d

# Run the API locally
dotnet run --project fraudRuleEngineService
```

## ??? Database Migrations

```bash
# Add a new migration
dotnet ef migrations add YourMigrationName --project fraudRuleEngineService

# Apply migrations to database
dotnet ef database update --project fraudRuleEngineService
```

## ?? Rebuild After Code Changes

### Docker Environment
```bash
# Rebuild and restart services
docker-compose up --build -d
```

### Local Development
```bash
# Build and run
dotnet build
dotnet run --project fraudRuleEngineService
```

## ?? Access Links

- **API Swagger UI**: http://localhost:8080/swagger
- **System Status Page**: http://localhost:8080/api/system
- **Health Check**: http://localhost:8080/health
- **API Base URL**: http://localhost:8080/api/transactions
