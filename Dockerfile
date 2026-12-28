# ---------- Stage 1: build ----------
# The full SDK image is large, but it is only used to compile the app
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy only the project file first and restore packages.
# Docker caches this layer, so packages are only downloaded again
# when the .csproj changes (not on every code change).
COPY GestaoDespesas.Api/GestaoDespesas.Api.csproj GestaoDespesas.Api/
RUN dotnet restore GestaoDespesas.Api/GestaoDespesas.Api.csproj

# Now copy the source code and publish an optimized Release build
COPY GestaoDespesas.Api/ GestaoDespesas.Api/
RUN dotnet publish GestaoDespesas.Api/GestaoDespesas.Api.csproj \
    -c Release -o /app/publish --no-restore

# ---------- Stage 2: runtime ----------
# The runtime image is much smaller: no SDK, no source code
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# The .NET 9 images listen on port 8080 by default
EXPOSE 8080

# Run as the built-in non-root user instead of root (security best practice)
USER $APP_UID

ENTRYPOINT ["dotnet", "GestaoDespesas.Api.dll"]