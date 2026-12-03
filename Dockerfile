# Multi-stage build: React -> ASP.NET Core API (serves the SPA from wwwroot)
FROM node:20-alpine AS web
WORKDIR /web
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY EventManagement.sln ./
COPY src/ src/
COPY tests/ tests/
RUN dotnet restore EventManagement.sln
RUN dotnet publish src/EventManagement.Api -c Release -o /app --no-restore
COPY --from=web /web/dist /app/wwwroot

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EventManagement.Api.dll"]
