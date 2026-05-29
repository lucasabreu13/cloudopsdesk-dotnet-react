# Desenho de Deploy no Azure

Este projeto foi pensado para rodar localmente com Docker Compose, mas o desenho abaixo mostra como eu levaria para Azure em um ambiente de producao ou homologacao.

## Recursos

- Azure Container Registry para armazenar imagens da API, Worker e Web.
- Azure Container Apps para API e Worker.
- Azure Static Web Apps ou Container Apps para o React.
- Azure SQL Database para persistencia operacional.
- Azure Cache for Redis para cache do dashboard.
- RabbitMQ gerenciado ou container dedicado para mensageria.
- Azure Key Vault para connection strings, JWT signing key e credenciais.
- Application Insights ou OpenTelemetry Collector para traces, metricas e logs.

## Variaveis Principais

```text
ConnectionStrings__SqlServer
ConnectionStrings__Redis
RabbitMq__HostName
RabbitMq__UserName
RabbitMq__Password
Jwt__Issuer
Jwt__Audience
Jwt__SigningKey
OTEL_EXPORTER_OTLP_ENDPOINT
```

## Pipeline Sugerida

1. Restaurar pacotes .NET e Node.
2. Compilar API, Worker e React.
3. Rodar testes xUnit.
4. Gerar imagens Docker da API, Worker e Web.
5. Publicar imagens no Azure Container Registry.
6. Atualizar revisoes do Azure Container Apps.
7. Executar smoke test em `/health`.

## Pontos de Producao

- Trocar a credencial demo por um provedor real, como Microsoft Entra ID.
- Guardar `Jwt__SigningKey` no Key Vault.
- Aplicar migrations EF Core via etapa controlada da pipeline.
- Definir autoscale da API por CPU/RPS e do Worker por profundidade de fila/outbox.
- Configurar alertas para erro 5xx, dead letters e latencia p95.
