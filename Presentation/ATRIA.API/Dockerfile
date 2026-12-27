# Atria API'sinin paketi (image).
# Ana klasörde üretilir:  docker build -f Presentation/ATRIA.API/Dockerfile -t atria-api .
# İçinde şifre ve anahtar YOK: ayarlar container açılırken dışarıdan verilir.

# ---------- 1) DERLEME: içinde .NET SDK olan büyük image, sonunda atılır ----------
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Önce sadece proje dosyaları: paketler değişmediyse Docker bu adımı tekrarlamaz (katman önbelleği)
COPY Core/ATRIA.Domain/ATRIA.Domain.csproj Core/ATRIA.Domain/
COPY Core/ATRIA.Application/ATRIA.Application.csproj Core/ATRIA.Application/
COPY Infrastructure/ATRIA.Persistence/ATRIA.Persistence.csproj Infrastructure/ATRIA.Persistence/
COPY Infrastructure/ATRIA.Infrastructure/ATRIA.Infrastructure.csproj Infrastructure/ATRIA.Infrastructure/
COPY Presentation/ATRIA.API/ATRIA.API.csproj Presentation/ATRIA.API/
RUN dotnet restore Presentation/ATRIA.API/ATRIA.API.csproj

# Sonra kodun tamamı
COPY Core/ Core/
COPY Infrastructure/ Infrastructure/
COPY Presentation/ATRIA.API/ Presentation/ATRIA.API/
RUN dotnet publish Presentation/ATRIA.API/ATRIA.API.csproj --configuration Release --no-restore --output /app

# ---------- 2) ÇALIŞTIRMA: sadece ASP.NET Core ve derlenmiş dosyalar ----------
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .

# Uygulama yönetici (root) olarak çalışmaz; yazabildiği tek yer log klasörü
RUN mkdir logs && chown $APP_UID logs
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "ATRIA.API.dll"]