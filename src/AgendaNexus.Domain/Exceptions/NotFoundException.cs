namespace AgendaNexus.Domain.Exceptions;

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} com identificador '{key}' não foi encontrado.") { }
}
