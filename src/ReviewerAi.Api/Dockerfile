FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src
COPY ["ReviewerAi.Api.csproj", "./"]
RUN dotnet restore "ReviewerAi.Api.csproj"
COPY . .
RUN dotnet publish "ReviewerAi.Api.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ReviewerAi.Api.dll"]
