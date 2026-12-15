# ---------- 1) Frontend (React + Vite) ----------
FROM node:22-alpine AS front
WORKDIR /f
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# ---------- 2) Backend (.NET) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /b
# Primero solo los .csproj: la restauración queda en caché mientras no cambien las dependencias.
COPY backend/Directory.Packages.props ./
COPY backend/src/Sgpe.Domain/*.csproj src/Sgpe.Domain/
COPY backend/src/Sgpe.Application/*.csproj src/Sgpe.Application/
COPY backend/src/Sgpe.Infrastructure/*.csproj src/Sgpe.Infrastructure/
COPY backend/src/Sgpe.Api/*.csproj src/Sgpe.Api/
RUN dotnet restore src/Sgpe.Api/Sgpe.Api.csproj
COPY backend/src/ src/
RUN dotnet publish src/Sgpe.Api/Sgpe.Api.csproj -c Release -o /out --no-restore

# ---------- 3) Imagen final: API + frontend estático en wwwroot ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /out .
COPY --from=front /f/dist ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "Sgpe.Api.dll"]
