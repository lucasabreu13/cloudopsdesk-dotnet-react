using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CloudOpsDesk.Api.Auth;
using CloudOpsDesk.Application.Common;
using CloudOpsDesk.Application.Tickets;
using CloudOpsDesk.Domain.Entities;
using CloudOpsDesk.Domain.Enums;
using CloudOpsDesk.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CloudOpsDesk.Api.Tests;

public sealed class TicketsApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Fact]
    public async Task Create_ticket_returns_created_response()
    {
        await using var factory = new CloudOpsDeskApiFactory();
        using var client = await CreateAuthenticatedClient(factory);

        var response = await client.PostAsJsonAsync(
            "/api/tenants/qa-squad/tickets",
            new CreateTicketRequest(
                "Pipeline falhou no deploy",
                "Build passou, mas etapa de publicacao recusou variavel obrigatoria.",
                TicketPriority.High,
                TicketSource.Portal,
                "devops@example.com",
                DateTimeOffset.UtcNow.AddHours(6)));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var ticket = await response.Content.ReadFromJsonAsync<TicketResponse>(JsonOptions);
        ticket!.Title.Should().Be("Pipeline falhou no deploy");
        ticket.Status.Should().Be(TicketStatus.Open);
    }

    [Fact]
    public async Task Create_ticket_with_same_idempotency_key_returns_existing_ticket()
    {
        await using var factory = new CloudOpsDeskApiFactory();
        using var client = await CreateAuthenticatedClient(factory);
        var request = new CreateTicketRequest(
            "Webhook duplicado de pedido",
            "O provedor reenviou o mesmo evento para a API.",
            TicketPriority.High,
            TicketSource.Api,
            "integracao@example.com",
            DateTimeOffset.UtcNow.AddHours(6),
            "provider-event-789");

        var firstResponse = await client.PostAsJsonAsync("/api/tenants/qa-squad/tickets", request);
        var secondResponse = await client.PostAsJsonAsync("/api/tenants/qa-squad/tickets", request);

        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var firstTicket = await firstResponse.Content.ReadFromJsonAsync<TicketResponse>(JsonOptions);
        var secondTicket = await secondResponse.Content.ReadFromJsonAsync<TicketResponse>(JsonOptions);

        secondTicket!.Id.Should().Be(firstTicket!.Id);
    }

    [Fact]
    public async Task Dashboard_returns_seeded_metrics()
    {
        await using var factory = new CloudOpsDeskApiFactory();
        using var client = await CreateAuthenticatedClient(factory);

        var dashboard = await client.GetFromJsonAsync<DashboardResponse>("/api/tenants/qa-squad/tickets/dashboard", JsonOptions);

        dashboard!.Tenant.Should().Be("QA Squad");
        dashboard.TotalTickets.Should().Be(1);
        dashboard.OpenTickets.Should().Be(1);
    }

    [Fact]
    public async Task Search_requires_authentication()
    {
        await using var factory = new CloudOpsDeskApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/tenants/qa-squad/tickets");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Search_returns_paged_ticket_response()
    {
        await using var factory = new CloudOpsDeskApiFactory();
        using var client = await CreateAuthenticatedClient(factory);

        var result = await client.GetFromJsonAsync<PagedResponse<TicketResponse>>(
            "/api/tenants/qa-squad/tickets?page=1&pageSize=10&sortBy=createdAt&sortDirection=desc",
            JsonOptions);

        result!.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle(ticket => ticket.Title == "Validar healthcheck SQL");
    }

    private static async Task<HttpClient> CreateAuthenticatedClient(
        CloudOpsDeskApiFactory factory,
        string role = "Admin",
        string tenantSlug = "qa-squad")
    {
        var client = factory.CreateClient();
        var tokenResponse = await client.PostAsJsonAsync(
            "/api/auth/token",
            new AuthTokenRequest("lucas.demo", "CloudOpsDesk!2026", role, tenantSlug));

        tokenResponse.EnsureSuccessStatusCode();
        var token = await tokenResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);

        return client;
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}

internal sealed class CloudOpsDeskApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"CloudOpsDesk.Api.Tests-{Guid.NewGuid()}";
    private readonly InMemoryDatabaseRoot _databaseRoot = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CloudOpsDeskDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CloudOpsDeskDbContext>>();
            services.AddDbContext<CloudOpsDeskDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName, _databaseRoot);
            });

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<CloudOpsDeskDbContext>();
            dbContext.Database.EnsureCreated();

            var tenant = new Tenant("QA Squad", "qa-squad");
            var ticket = new ServiceTicket(
                tenant.Id,
                "Validar healthcheck SQL",
                "Healthcheck precisa retornar OK antes da release.",
                TicketPriority.Medium,
                TicketSource.Portal,
                "qa@example.com",
                DateTimeOffset.UtcNow.AddDays(1));

            dbContext.Tenants.Add(tenant);
            dbContext.ServiceTickets.Add(ticket);
            dbContext.SaveChanges();
        });
    }
}
