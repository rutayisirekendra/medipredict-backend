# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies
COPY ["MediPredict/MediPredict.csproj", "MediPredict/"]
RUN dotnet restore "MediPredict/MediPredict.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/MediPredict"
RUN dotnet build "MediPredict.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "MediPredict.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080

# Copy published app
COPY --from=publish /app/publish .

# Create necessary directories
RUN mkdir -p /app/Logs /app/wwwroot/uploads

# Set environment variable to listen on all interfaces
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "MediPredict.dll"]
