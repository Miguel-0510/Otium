# Imagen de build - SDK de .NET 10.0
# TODO (R-03): fijar imagen base por digest (sha256:...) antes de publicar en produccion.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Cache de restore: copia los csproj primero para aprovechar capas.
COPY ["Otium.csproj", "./"]
COPY ["Otium.Data/Otium.Data.csproj", "Otium.Data/"]
COPY ["Otium.Data.Migrations.PostgreSql/Otium.Data.Migrations.PostgreSql.csproj", "Otium.Data.Migrations.PostgreSql/"]
RUN dotnet restore "Otium.csproj" --disable-parallel

COPY . .
RUN dotnet publish "Otium.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Imagen de runtime - ASP.NET Core 10.0
# TODO (R-03): fijar imagen base por digest (sha256:...) antes de publicar en produccion.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Healthcheck funcional: curl no esta en la imagen aspnet por defecto. Se instala
# antes de cambiar de usuario porque apt-get requiere root.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# La imagen aspnet:10.0 ya incluye el grupo y el usuario no root 'app'.
# Se crea solo si faltara en una imagen base distinta, evitando fallar por duplicado.
RUN (getent group app >/dev/null 2>&1 || groupadd -r app) \
    && (id -u app >/dev/null 2>&1 || useradd -r -g app -d /app -s /sbin/nologin app)

COPY --from=build /app/publish .

# Directorio unificado de datos (libros, claves de Data Protection, base de datos).
# Permisos restrictivos: solo el usuario app puede leer/escribir.
RUN mkdir -p /data && chown -R app:app /data && chmod 750 /data

USER app

ENV DOTNET_GCServer=0
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
ENV DOTNET_EnableDiagnostics=0
ENV PORT=8080

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=10s --retries=3 --start-period=40s \
    CMD curl -f "http://localhost:${PORT:-8080}/health" || exit 1

ENTRYPOINT ["dotnet", "Otium.dll"]
