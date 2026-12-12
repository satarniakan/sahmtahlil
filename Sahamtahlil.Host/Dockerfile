# ایمیج اجرایی میزبان. از ریشهٔ ریپو build می‌شود:
#   docker build -f Sahamtahlil.Host/Dockerfile -t platform-host .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props global.json ./
COPY Sahamtahlil.Domain/ ./Sahamtahlil.Domain/
COPY Sahamtahlil.Hostlication/ ./Sahamtahlil.Hostlication/
COPY Sahamtahlil.Infrastructure/ ./Sahamtahlil.Infrastructure/
COPY Sahamtahlil.Host/ ./Sahamtahlil.Host/
RUN dotnet publish Sahamtahlil.Host/Sahamtahlil.Host.csproj -c Release -o /app/publish --nologo

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Sahamtahlil.Host.dll"]
