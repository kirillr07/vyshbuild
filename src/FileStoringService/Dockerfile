FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY src/FileStoringService/FileStoringService.csproj src/FileStoringService/
RUN dotnet restore src/FileStoringService/FileStoringService.csproj

COPY src/FileStoringService/ src/FileStoringService/
RUN dotnet publish src/FileStoringService/FileStoringService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

EXPOSE 8080
COPY --from=build /app/publish ./

ENTRYPOINT ["dotnet", "FileStoringService.dll"]
