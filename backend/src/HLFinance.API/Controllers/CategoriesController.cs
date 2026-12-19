using HLFinance.API.Filters;
using HLFinance.Application.Categories;
using HLFinance.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[RequireTenant]
[Route("api/v1/[controller]")]
public sealed class CategoriesController : ControllerBase
{
    private readonly CategoryService _service;

    public CategoriesController(CategoryService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> List(
        [FromQuery] CategoryType? type,
        [FromQuery] bool? isActive,
        CancellationToken ct)
        => Ok(await _service.ListAsync(type, isActive, ct));

    [HttpPost]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/categories/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<CategoryDto>> Update(Guid id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpPatch("{id:guid}/status")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<CategoryDto>> SetStatus(Guid id, [FromQuery] bool isActive, CancellationToken ct)
        => Ok(await _service.SetStatusAsync(id, isActive, ct));
}
