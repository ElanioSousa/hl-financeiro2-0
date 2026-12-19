using HLFinance.API.Filters;
using HLFinance.Application.Contacts;
using HLFinance.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[RequireTenant]
[Route("api/v1/[controller]")]
public sealed class ContactsController : ControllerBase
{
    private readonly ContactService _service;

    public ContactsController(ContactService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ContactDto>>> List(
        [FromQuery] ContactType? contactType,
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        CancellationToken ct)
        => Ok(await _service.ListAsync(contactType, search, isActive, ct));

    [HttpPost]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<ContactDto>> Create([FromBody] CreateContactRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/contacts/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<ContactDto>> Update(Guid id, [FromBody] UpdateContactRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpPatch("{id:guid}/status")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<ContactDto>> SetStatus(Guid id, [FromQuery] bool isActive, CancellationToken ct)
        => Ok(await _service.SetStatusAsync(id, isActive, ct));
}
