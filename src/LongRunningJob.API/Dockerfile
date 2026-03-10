# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files for restore
COPY src/LongRunningJob.Core/LongRunningJob.Core.csproj LongRunningJob.Core/
COPY src/LongRunningJob.Infrastructure/LongRunningJob.Infrastructure.csproj LongRunningJob.Infrastructure/
COPY src/LongRunningJob.API/LongRunningJob.API.csproj LongRunningJob.API/
RUN dotnet restore "LongRunningJob.API/LongRunningJob.API.csproj"

# Copy all source
COPY src/LongRunningJob.Core/ LongRunningJob.Core/
COPY src/LongRunningJob.Infrastructure/ LongRunningJob.Infrastructure/
COPY src/LongRunningJob.API/ LongRunningJob.API/

# Publish
RUN dotnet publish "LongRunningJob.API/LongRunningJob.API.csproj" \
    -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime
RUN apk add --no-cache curl && adduser -D appuser
WORKDIR /app
COPY --from=build /app/publish .
USER appuser
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000
ENTRYPOINT ["dotnet", "LongRunningJob.API.dll"]
