#!/bin/bash
set -e

echo "Waiting for PostgreSQL to be ready..."
until pg_isready -h postgres -p 5432 -U postgres; do
  echo "PostgreSQL is unavailable - sleeping"
  sleep 2
done

echo "PostgreSQL is ready!"

echo "Running Entity Framework migrations..."
dotnet ef database update --no-build

echo "Starting application..."
exec dotnet fraudRuleEngineService.dll