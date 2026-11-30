# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY global.json ./
COPY ShopMVC/ShopMVC.csproj ShopMVC/
RUN dotnet restore ShopMVC/ShopMVC.csproj

COPY ShopMVC/ ShopMVC/
RUN dotnet publish ShopMVC/ShopMVC.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "ShopMVC.dll"]
