FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SmartPlanner.API.csproj ./
RUN dotnet restore SmartPlanner.API.csproj

COPY . ./
RUN dotnet publish SmartPlanner.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=10000

COPY --from=build /app/publish ./

EXPOSE 10000

ENTRYPOINT ["dotnet", "SmartPlanner.API.dll"]
