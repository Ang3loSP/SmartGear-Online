# ============================================================================
# SmartGear Online — Production Dockerfile
# Multi-stage build: SDK image for build, runtime image for execution.
# ============================================================================

# ------------------------------------------------
# Stage 1: Build
# ------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files first for better layer caching
COPY ["SmartGear Online.sln", "./"]
COPY ["SmartGear Online.csproj", "SmartGear Online.csproj"]
COPY ["SmartGearOnline.Tests/SmartGearOnline.Tests.csproj", "SmartGearOnline.Tests/"]

RUN dotnet restore "SmartGear Online.sln"

# Copy everything else and build
COPY . .
WORKDIR "/src/."
RUN dotnet build "SmartGear Online.csproj" -c Release -o /app/build

# ------------------------------------------------
# Stage 2: Publish
# ------------------------------------------------
FROM build AS publish
RUN dotnet publish "SmartGear Online.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ------------------------------------------------
# Stage 3: Runtime
# ------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Non-root user for security
RUN adduser --disabled-password --gecos "" --uid 1000 appuser
USER appuser

# Expose ASP.NET Core ports
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Health check endpoint
HEALTHCHECK --interval=30s --timeout=10s --start-period=10s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SmartGear Online.dll"]
