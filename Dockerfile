# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project file and restore dependencies
COPY ["fraudRuleEngineService/fraudRuleEngineService.csproj", "fraudRuleEngineService/"]
RUN dotnet restore "fraudRuleEngineService/fraudRuleEngineService.csproj"

# Copy source code and build
COPY . .
WORKDIR "/src/fraudRuleEngineService"
RUN dotnet build "fraudRuleEngineService.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "fraudRuleEngineService.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Install PostgreSQL client tools for migrations
RUN apt-get update && apt-get install -y postgresql-client && rm -rf /var/lib/apt/lists/*

# Copy published app
COPY --from=publish /app/publish .

# Create logs directory
RUN mkdir -p /app/logs

# Install EF Core tools globally
RUN dotnet tool install --global dotnet-ef --version 8.0.8
ENV PATH="$PATH:/root/.dotnet/tools"

# Copy migration script
COPY docker-entrypoint.sh /usr/local/bin/
RUN chmod +x /usr/local/bin/docker-entrypoint.sh

EXPOSE 80 443

ENTRYPOINT ["/usr/local/bin/docker-entrypoint.sh"]