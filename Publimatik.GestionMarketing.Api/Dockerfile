# Dockerfile for Publimatik .NET 9 API Enhanced
# Build from the parent directory: docker build -f Publimatik.GestionMarketing.Api/Dockerfile .

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copier les fichiers csproj et restaurer les dépendances
COPY ["Publimatik.GestionMarketing.Api/Publimatik.GestionMarketing.Api.csproj", "Publimatik.GestionMarketing.Api/"]
COPY ["ManagementEndPoint/Publimatik.Marketing.Application/Publimatik.Marketing.Application.csproj", "ManagementEndPoint/Publimatik.Marketing.Application/"]
COPY ["ManagementEndPoint/Publimatik.Marketing.Domain/Publimatik.Marketing.Domain.csproj", "ManagementEndPoint/Publimatik.Marketing.Domain/"]
COPY ["ManagementEndPoint/Publimatik.Marketing.Infrastructure/Publimatik.Marketing.Infrastructure.csproj", "ManagementEndPoint/Publimatik.Marketing.Infrastructure/"]

RUN dotnet restore "Publimatik.GestionMarketing.Api/Publimatik.GestionMarketing.Api.csproj"

# Copier tous les fichiers et construire l'application
COPY . .

WORKDIR "/src/Publimatik.GestionMarketing.Api"
RUN dotnet build "Publimatik.GestionMarketing.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Publimatik.GestionMarketing.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app

# Créer les dossiers nécessaires
RUN mkdir -p /app/logs
RUN mkdir -p /app/media

# Copier les fichiers publiés
COPY --from=publish /app/publish .

# Définir l'entrypoint
ENTRYPOINT ["dotnet", "Publimatik.GestionMarketing.Api.dll"]

# Labels
LABEL maintainer="Publimatik Support <support@publimatik.com>"
LABEL version="2.0"
LABEL description="Publimatik API - Clean Architecture Edition"
