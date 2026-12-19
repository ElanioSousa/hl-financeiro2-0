namespace HLFinance.Domain.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string message, string code = "domain_error")
        : base(message)
    {
        Code = code;
    }
}

public sealed class TenantAccessDeniedException : DomainException
{
    public TenantAccessDeniedException(string message = "Acesso negado à empresa informada.")
        : base(message, "tenant_access_denied")
    {
    }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message)
        : base(message, "not_found")
    {
    }
}
