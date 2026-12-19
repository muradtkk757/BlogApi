FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY BlogApi.sln ./
COPY src/BlogApi/BlogApi.csproj src/BlogApi/
RUN dotnet restore src/BlogApi/BlogApi.csproj

COPY src/BlogApi/ src/BlogApi/
RUN dotnet publish src/BlogApi/BlogApi.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "BlogApi.dll"]
