# ============================================================
# Dockerfile para Facturapro (ASP.NET Core 8.0)
# ============================================================

# Etapa 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar archivos de proyecto primero (para aprovechar cache de capas)
COPY Facturapro.csproj ./
RUN dotnet restore Facturapro.csproj

# Copiar todo el codigo fuente
COPY . .

# Compilar y publicar
RUN dotnet publish Facturapro.csproj -c Release -o /app/publish --no-restore

# Etapa 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Crear usuario no-root por seguridad
RUN adduser --disabled-password --gecos "" facturapro

# Copiar la aplicacion publicada
COPY --from=build /app/publish .

# Variables de entorno por defecto
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:80

# Puerto expuesto
EXPOSE 80

# Cambiar al usuario no-root
USER facturapro

# Punto de entrada
ENTRYPOINT ["dotnet", "Facturapro.dll"]
