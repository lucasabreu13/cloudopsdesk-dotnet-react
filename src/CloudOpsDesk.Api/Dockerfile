FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY CloudOpsDesk.sln ./
COPY src/CloudOpsDesk.Domain/CloudOpsDesk.Domain.csproj src/CloudOpsDesk.Domain/
COPY src/CloudOpsDesk.Application/CloudOpsDesk.Application.csproj src/CloudOpsDesk.Application/
COPY src/CloudOpsDesk.Infrastructure/CloudOpsDesk.Infrastructure.csproj src/CloudOpsDesk.Infrastructure/
COPY src/CloudOpsDesk.Api/CloudOpsDesk.Api.csproj src/CloudOpsDesk.Api/
RUN dotnet restore src/CloudOpsDesk.Api/CloudOpsDesk.Api.csproj
COPY . .
RUN dotnet publish src/CloudOpsDesk.Api/CloudOpsDesk.Api.csproj -c Release -o /app/publish --no-restore

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CloudOpsDesk.Api.dll"]
