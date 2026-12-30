# Imagen de build - SDK de .NET 10.0 (fijada por digest multi-arch)
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:20ea3ff66cb468380b277c332b64cf816a385e44179a11f43fbd9385de4b0f60 AS build
WORKDIR /src

# Cache de restore: copia los csproj primero para aprovechar capas.
COPY ["Otium.csproj", "./"]
COPY ["Otium.Data/Otium.Data.csproj", "Otium.Data/"]
COPY ["Otium.Data.Migrations.PostgreSql/Otium.Data.Migrations.PostgreSql.csproj", "Otium.Data.Migrations.PostgreSql/"]
RUN dotnet restore "Otium.csproj" --disable-parallel

COPY . .
RUN dotnet publish "Otium.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Imagen de runtime - ASP.NET Core 10.0 (fijada por digest multi-arch)
FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:482bca7e7729e4a3231f67968b91a9ae167943e8d9f1c9b3e8f4ec0216c3afeb AS final
WORKDIR /app

# Healthcheck funcional: curl no esta en la imagen aspnet por defecto. Se instala
# antes de cambiar de usuario porque apt-get requiere root.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# La imagen aspnet:10.0 ya incluye el grupo y el usuario no root 'app' (UID/GID 1654).
# Se crea solo si faltara en una imagen base distinta, evitando fallar por duplicado.
RUN (getent group app >/dev/null 2>&1 || groupadd -r app) \
    && (id -u app >/dev/null 2>&1 || useradd -r -g app -d /app -s /sbin/nologin app)

COPY --from=build /app/publish .

# Directorio unificado de datos (libros, claves de Data Protection, estado del respaldo).
# Permisos restrictivos: solo el usuario app puede leer/escribir.
RUN mkdir -p /data && chown -R app:app /data && chmod 750 /data

USER app

# Coherente con ServerGarbageCollection=false e InvariantGlobalization=true del csproj.
ENV DOTNET_GCServer=0
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
ENV DOTNET_EnableDiagnostics=0
ENV PORT=8080

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=10s --retries=3 --start-period=40s \
    CMD curl -fsS "http://localhost:${PORT:-8080}/health" || exit 1

ENTRYPOINT ["dotnet", "Otium.dll"]
