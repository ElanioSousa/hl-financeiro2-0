using FluentValidation;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Entities;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.Categories;

public sealed record CategoryDto(Guid Id, string Name, CategoryType Type, bool IsSystem, bool IsActive);
public sealed record CreateCategoryRequest(string Name, CategoryType Type);
public sealed record UpdateCategoryRequest(string Name, CategoryType Type, bool IsActive);

public sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Nome da categoria é obrigatório.").MaximumLength(120);
        RuleFor(x => x.Type).IsInEnum();
    }
}

public sealed class UpdateCategoryValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Type).IsInEnum();
    }
}

public sealed class CategoryService
{
    private readonly IAppDbContext _db;
    private readonly IValidator<CreateCategoryRequest> _createValidator;
    private readonly IValidator<UpdateCategoryRequest> _updateValidator;

    public CategoryService(
        IAppDbContext db,
        IValidator<CreateCategoryRequest> createValidator,
        IValidator<UpdateCategoryRequest> updateValidator)
    {
        _db = db;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CategoryType? type, bool? isActive, CancellationToken ct)
    {
        var query = _db.Categories.AsNoTracking();
        if (type.HasValue)
            query = query.Where(x => x.Type == type.Value);
        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        return await query
            .OrderBy(x => x.Type)
            .ThenBy(x => x.Name)
            .Select(x => new CategoryDto(x.Id, x.Name, x.Type, x.IsSystem, x.IsActive))
            .ToListAsync(ct);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var category = new Category
        {
            Name = request.Name.Trim(),
            Type = request.Type,
            IsSystem = false,
            IsActive = true
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        return new CategoryDto(category.Id, category.Name, category.Type, category.IsSystem, category.IsActive);
    }

    public async Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var category = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Categoria não encontrada.");

        category.Name = request.Name.Trim();
        category.Type = request.Type;
        category.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.Type, category.IsSystem, category.IsActive);
    }

    public async Task<CategoryDto> SetStatusAsync(Guid id, bool isActive, CancellationToken ct)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Categoria não encontrada.");

        category.IsActive = isActive;
        await _db.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.Type, category.IsSystem, category.IsActive);
    }
}
