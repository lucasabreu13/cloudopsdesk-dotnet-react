FROM mcr.microsoft.com/dotnet/runtime:9.0 AS runtime
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY CloudOpsDesk.sln ./
COPY src/CloudOpsDesk.Domain/CloudOpsDesk.Domain.csproj src/CloudOpsDesk.Domain/
COPY src/CloudOpsDesk.Application/CloudOpsDesk.Application.csproj src/CloudOpsDesk.Application/
COPY src/CloudOpsDesk.Infrastructure/CloudOpsDesk.Infrastructure.csproj src/CloudOpsDesk.Infrastructure/
COPY src/CloudOpsDesk.Worker/CloudOpsDesk.Worker.csproj src/CloudOpsDesk.Worker/
RUN dotnet restore src/CloudOpsDesk.Worker/CloudOpsDesk.Worker.csproj
COPY . .
RUN dotnet publish src/CloudOpsDesk.Worker/CloudOpsDesk.Worker.csproj -c Release -o /app/publish --no-restore

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CloudOpsDesk.Worker.dll"]
