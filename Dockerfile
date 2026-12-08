# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copia apenas os .csproj primeiro para aproveitar cache de camadas no restore
COPY src/AgendaNexus.Domain/AgendaNexus.Domain.csproj src/AgendaNexus.Domain/
COPY src/AgendaNexus.Application/AgendaNexus.Application.csproj src/AgendaNexus.Application/
COPY src/AgendaNexus.Infrastructure/AgendaNexus.Infrastructure.csproj src/AgendaNexus.Infrastructure/
COPY src/AgendaNexus.API/AgendaNexus.API.csproj src/AgendaNexus.API/

RUN dotnet restore src/AgendaNexus.API/AgendaNexus.API.csproj

# Copia o restante do código-fonte e publica em Release
COPY src/ src/
RUN dotnet publish src/AgendaNexus.API/AgendaNexus.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Stage 2: Runtime enxuto (non-root nativo do .NET 8)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID
ENTRYPOINT ["dotnet", "AgendaNexus.API.dll"]
