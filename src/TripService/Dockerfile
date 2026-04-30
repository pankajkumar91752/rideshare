FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["TripService/TripService.csproj", "TripService/"]
COPY ["RideSharing.Shared/RideSharing.Shared.csproj", "RideSharing.Shared/"]
RUN dotnet restore "TripService/TripService.csproj"
COPY . .
WORKDIR /src/TripService
RUN dotnet publish "TripService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80
ENTRYPOINT ["dotnet", "TripService.dll"]
