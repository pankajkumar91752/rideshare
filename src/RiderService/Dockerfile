FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["RiderService/RiderService.csproj", "RiderService/"]
COPY ["RideSharing.Shared/RideSharing.Shared.csproj", "RideSharing.Shared/"]
RUN dotnet restore "RiderService/RiderService.csproj"
COPY . .
WORKDIR /src/RiderService
RUN dotnet publish "RiderService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80
ENTRYPOINT ["dotnet", "RiderService.dll"]
