# Stage 1: Build da SPA React Router + Leaflet.js (pnpm)
FROM node:22-alpine AS frontend-build
WORKDIR /src/frontend

RUN corepack enable

COPY src/frontend/package.json src/frontend/pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile

COPY src/frontend/ ./
RUN pnpm build

# Stage 2: Build e publish do backend ASP.NET Core (.NET 9)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS backend-build
WORKDIR /src

COPY src/backend/Calculon/Calculon/Calculon.csproj src/backend/Calculon/Calculon/
RUN dotnet restore src/backend/Calculon/Calculon/Calculon.csproj

COPY src/backend/Calculon/Calculon/ src/backend/Calculon/Calculon/
RUN dotnet publish src/backend/Calculon/Calculon/Calculon.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Stage 3: Runtime ASP.NET Core servindo API + SPA em wwwroot
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

COPY --from=backend-build /app/publish ./
RUN rm -rf ./wwwroot
COPY --from=frontend-build /src/frontend/build/client ./wwwroot

ENV ASPNETCORE_URLS=http://+:8080 \
    Mapa__UsarMockBh=true

EXPOSE 8080

ENTRYPOINT ["dotnet", "Calculon.dll"]
