FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY src/FileAnalysisService/FileAnalysisService.csproj src/FileAnalysisService/
RUN dotnet restore src/FileAnalysisService/FileAnalysisService.csproj

COPY src/FileAnalysisService/ src/FileAnalysisService/
RUN dotnet publish src/FileAnalysisService/FileAnalysisService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

EXPOSE 8080
COPY --from=build /app/publish ./

ENTRYPOINT ["dotnet", "FileAnalysisService.dll"]
