#!/bin/bash
set -e

echo "Esperando PostgreSQL..."
sleep 10

echo "Aplicando migraciones..."
dotnet Tienda.Api.dll --migrate

echo "Iniciando aplicación..."
exec dotnet Tienda.Api.dll