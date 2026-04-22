# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /app

# Copy project file and restore
COPY Velex.csproj ./
RUN dotnet restore

# Copy all source code
COPY . ./

# Build and publish release
RUN dotnet publish -c Release -o out

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app

# Copy publish from build stage
COPY --from=build /app/out .

# Create uploads and logs folders with proper permissions
USER root
RUN mkdir -p /app/wwwroot/uploads/mapping \
    && mkdir -p /app/wwwroot/uploads/monitoring/activities \
    && mkdir -p /app/wwwroot/uploads/monitoring/repairs \
    && mkdir -p /app/wwwroot/uploads/monitoring/issues \
    && mkdir -p /app/wwwroot/uploads/templates \
    && mkdir -p /app/logs \
    && chown -R www-data:www-data /app/wwwroot/uploads /app/logs \
    && chmod -R 755 /app/wwwroot/uploads /app/logs

# Expose volume for persistent logs
VOLUME ["/app/logs","/app/wwwroot/uploads"]

# Environment variables
ENV ASPNETCORE_URLS=http://+:8000
ENV DOTNET_ENVIRONMENT=Production

# Expose application port
EXPOSE 8000

RUN echo "fs.file-max = 2097152" >> /etc/sysctl.conf

# Switch to www-data for safer file operations
USER www-data

# Run application
ENTRYPOINT ["dotnet", "Velex.dll"]
