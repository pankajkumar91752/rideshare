FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["DriverService/DriverService.csproj", "DriverService/"]
COPY ["RideSharing.Shared/RideSharing.Shared.csproj", "RideSharing.Shared/"]
RUN dotnet restore "DriverService/DriverService.csproj"
COPY . .
WORKDIR /src/DriverService
RUN dotnet publish "DriverService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80
ENTRYPOINT ["dotnet", "DriverService.dll"]
