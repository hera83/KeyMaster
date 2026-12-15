# KeyMaster: bygges med løsningens rod som context (docker compose build eller docker build -f keymaster/Dockerfile .)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY keymaster/keymaster.csproj keymaster/
RUN dotnet restore keymaster/keymaster.csproj
COPY . .
RUN dotnet publish keymaster/keymaster.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# Databaser (app.db, log.db og login-cookiernes nøgler) og filer ligger i volumes. Mapperne ejes af app-brugeren, så nye volumes arver rettighederne.
RUN mkdir -p /app/app_dbs /app/app_files && chown -R $APP_UID /app/app_dbs /app/app_files
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
ENV TZ=Europe/Copenhagen
EXPOSE 8080
# /Health/Ready svarer 200, når databasen svarer og overvågningen kører. Image'et har hverken curl eller wget, så bash taler HTTP over /dev/tcp.
HEALTHCHECK --interval=30s --timeout=5s --start-period=60s --retries=3 \
    CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /Health/Ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && head -n 1 <&3 | grep -q ' 200 '"]
ENTRYPOINT ["dotnet", "keymaster.dll"]
