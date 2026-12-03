# syntax=docker/dockerfile:1

# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached until a project file changes.
COPY global.json Directory.Build.props ./
COPY src/ShadowBot/ShadowBot.csproj src/ShadowBot/
RUN dotnet restore src/ShadowBot/ShadowBot.csproj

COPY src/ src/
RUN dotnet publish src/ShadowBot/ShadowBot.csproj \
    --configuration Release \
    --no-restore \
    --output /app \
    -p:UseAppHost=false

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/runtime:11.0 AS final
WORKDIR /app
ENV DOTNET_ENVIRONMENT=Production
COPY --from=build /app .

# Run as the image's built-in non-root user.
USER $APP_UID

# The token is supplied at run time: docker run -e Discord__Token=... shadow-bot
ENTRYPOINT ["dotnet", "ShadowBot.dll"]
