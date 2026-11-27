FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5115

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ElsaServer/ElsaServer.csproj", "ElsaServer/"]
COPY ["src/Elsa.Extensions.Drools/Elsa.Extensions.Drools.csproj", "src/Elsa.Extensions.Drools/"]
RUN dotnet restore "ElsaServer/ElsaServer.csproj"

COPY . .
RUN dotnet publish "ElsaServer/ElsaServer.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

# SQLite DB lives in /app/data so it can be mounted as a volume.
ENV Drools__ConnectionString="Data Source=/app/data/elsa.sqlite.db"

ENTRYPOINT ["dotnet", "ElsaServer.dll"]
