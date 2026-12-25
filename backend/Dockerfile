FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore Ashkan.Pharmacy.sln
RUN dotnet publish src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 ASPNETCORE_ENVIRONMENT=Production
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data/prescriptions && chown -R $APP_UID /app/App_Data
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Ashkan.Pharmacy.Api.dll"]
