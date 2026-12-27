# Atria yönlendiricisinin paketi (image).
# Ana klasörde üretilir:  docker build -f Presentation/ATRIA.Gateway/Dockerfile -t atria-gateway .

# ---------- 1) DERLEME ----------
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY Presentation/ATRIA.Gateway/ATRIA.Gateway.csproj Presentation/ATRIA.Gateway/
RUN dotnet restore Presentation/ATRIA.Gateway/ATRIA.Gateway.csproj

COPY Presentation/ATRIA.Gateway/ Presentation/ATRIA.Gateway/
RUN dotnet publish Presentation/ATRIA.Gateway/ATRIA.Gateway.csproj --configuration Release --no-restore --output /app

# ---------- 2) ÇALIŞTIRMA ----------
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "ATRIA.Gateway.dll"]