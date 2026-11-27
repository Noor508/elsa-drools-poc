FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 6002

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ElsaStudioBlazorWasm/ElsaStudioBlazorWasm.csproj", "ElsaStudioBlazorWasm/"]
COPY ["src/Elsa.Extensions.Drools.Studio/Elsa.Extensions.Drools.Studio.csproj", "src/Elsa.Extensions.Drools.Studio/"]
RUN dotnet restore "ElsaStudioBlazorWasm/ElsaStudioBlazorWasm.csproj"

COPY . .
RUN dotnet publish "ElsaStudioBlazorWasm/ElsaStudioBlazorWasm.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ElsaStudioBlazorWasm.dll"]
