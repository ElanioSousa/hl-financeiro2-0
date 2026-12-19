using FluentValidation;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Entities;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.Contacts;

public sealed record ContactDto(
    Guid Id,
    string Name,
    string? Document,
    ContactType ContactType,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    bool IsActive);

public sealed record CreateContactRequest(
    string Name,
    string? Document,
    ContactType ContactType,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes);

public sealed record UpdateContactRequest(
    string Name,
    string? Document,
    ContactType ContactType,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    bool IsActive);

public sealed class CreateContactValidator : AbstractValidator<CreateContactRequest>
{
    public CreateContactValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(180);
        RuleFor(x => x.ContactType).IsInEnum();
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email)).MaximumLength(200);
        RuleFor(x => x.Document).MaximumLength(20);
    }
}

public sealed class UpdateContactValidator : AbstractValidator<UpdateContactRequest>
{
    public UpdateContactValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(180);
        RuleFor(x => x.ContactType).IsInEnum();
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email)).MaximumLength(200);
    }
}

public sealed class ContactService
{
    private readonly IAppDbContext _db;
    private readonly IValidator<CreateContactRequest> _createValidator;
    private readonly IValidator<UpdateContactRequest> _updateValidator;

    public ContactService(
        IAppDbContext db,
        IValidator<CreateContactRequest> createValidator,
        IValidator<UpdateContactRequest> updateValidator)
    {
        _db = db;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<ContactDto>> ListAsync(
        ContactType? contactType,
        string? search,
        bool? isActive,
        CancellationToken ct)
    {
        var query = _db.Contacts.AsNoTracking();

        if (contactType.HasValue)
            query = query.Where(x => x.ContactType == contactType.Value || x.ContactType == ContactType.Both);
        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Name.ToLower().Contains(term) || (x.Document != null && x.Document.Contains(term)));
        }

        return await query
            .OrderBy(x => x.Name)
            .Select(x => MapDto(x))
            .ToListAsync(ct);
    }

    public async Task<ContactDto> CreateAsync(CreateContactRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var contact = new Contact
        {
            Name = request.Name.Trim(),
            Document = string.IsNullOrWhiteSpace(request.Document) ? null : new string(request.Document.Where(char.IsDigit).ToArray()),
            ContactType = request.ContactType,
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim().ToLowerInvariant(),
            Address = request.Address?.Trim(),
            Notes = request.Notes?.Trim(),
            IsActive = true
        };

        _db.Contacts.Add(contact);
        await _db.SaveChangesAsync(ct);
        return MapDto(contact);
    }

    public async Task<ContactDto> UpdateAsync(Guid id, UpdateContactRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var contact = await _db.Contacts.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Cliente/Fornecedor não encontrado.");

        contact.Name = request.Name.Trim();
        contact.Document = string.IsNullOrWhiteSpace(request.Document) ? null : new string(request.Document.Where(char.IsDigit).ToArray());
        contact.ContactType = request.ContactType;
        contact.Phone = request.Phone?.Trim();
        contact.Email = request.Email?.Trim().ToLowerInvariant();
        contact.Address = request.Address?.Trim();
        contact.Notes = request.Notes?.Trim();
        contact.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return MapDto(contact);
    }

    public async Task<ContactDto> SetStatusAsync(Guid id, bool isActive, CancellationToken ct)
    {
        var contact = await _db.Contacts.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Cliente/Fornecedor não encontrado.");

        contact.IsActive = isActive;
        await _db.SaveChangesAsync(ct);
        return MapDto(contact);
    }

    private static ContactDto MapDto(Contact x) => new(
        x.Id, x.Name, x.Document, x.ContactType, x.Phone, x.Email, x.Address, x.Notes, x.IsActive);
}
