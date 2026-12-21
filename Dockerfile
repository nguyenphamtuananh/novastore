# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first for layer caching
COPY NovaStore.sln ./
COPY NovaStore.Domain/NovaStore.Domain.csproj NovaStore.Domain/
COPY NovaStore.Application/NovaStore.Application.csproj NovaStore.Application/
COPY NovaStore.Infrastructure/NovaStore.Infrastructure.csproj NovaStore.Infrastructure/
COPY NovaStore.Web/NovaStore.Web.csproj NovaStore.Web/

RUN dotnet restore NovaStore.sln

# Copy remaining source and publish
COPY . .
WORKDIR /src/NovaStore.Web
RUN dotnet publish NovaStore.Web.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root user for security
RUN groupadd --system novastore && useradd --system --gid novastore --create-home novastore \
    && mkdir -p /app/data /app/wwwroot/uploads/products /app/wwwroot/uploads/avatars \
    && chown -R novastore:novastore /app

COPY --from=build --chown=novastore:novastore /app/publish .

USER novastore

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080

EXPOSE 8080

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet NovaStore.Web.dll"]
