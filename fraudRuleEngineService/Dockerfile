# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj file and restore dependencies
COPY ["fraudRuleEngineService/fraudRuleEngineService.csproj", "fraudRuleEngineService/"]
RUN dotnet restore "fraudRuleEngineService/fraudRuleEngineService.csproj"

# Copy the rest of the source code
COPY . .
WORKDIR "/src/fraudRuleEngineService"

# Build the application
RUN dotnet build "fraudRuleEngineService.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "fraudRuleEngineService.csproj" -c Release -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app

# Switch to root user to install packages
USER root

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy the published application
COPY --from=publish /app/publish .

# Create logs directory
RUN mkdir -p /app/logs

# Create app user and set ownership
RUN groupadd -r appuser && useradd -r -g appuser appuser
RUN chown -R appuser:appuser /app

# Switch back to app user
USER appuser

# Set the entry point
ENTRYPOINT ["dotnet", "fraudRuleEngineService.dll"]