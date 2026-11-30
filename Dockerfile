# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["NuGet.Config", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["SIMS.Domain/SIMS.Domain.csproj", "SIMS.Domain/"]
COPY ["SIMS.Application/SIMS.Application.csproj", "SIMS.Application/"]
COPY ["SIMS.Persistence/SIMS.Persistence.csproj", "SIMS.Persistence/"]
COPY ["SIMS.Infrastructure/SIMS.Infrastructure.csproj", "SIMS.Infrastructure/"]
COPY ["SIMS.Web/SIMS.Web.csproj", "SIMS.Web/"]

RUN dotnet restore "SIMS.Web/SIMS.Web.csproj"

# Copy all source code
COPY . .
WORKDIR "/src/SIMS.Web"
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SIMS.Web.dll"]
