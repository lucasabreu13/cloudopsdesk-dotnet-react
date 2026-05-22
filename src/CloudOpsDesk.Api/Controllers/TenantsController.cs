using CloudOpsDesk.Application.Tenants;
using Microsoft.AspNetCore.Mvc;

namespace CloudOpsDesk.Api.Controllers;

[ApiController]
[Route("api/tenants")]
public sealed class TenantsController(TenantService tenants) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TenantResponse>>> List(CancellationToken cancellationToken)
    {
        return Ok(await tenants.ListAsync(cancellationToken));
    }
}
