using System.Text.RegularExpressions;
using AgendaNexus.Domain.Exceptions;

namespace AgendaNexus.Domain.Entities;

public sealed partial class Contact
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public bool IsActive { get; private set; }
    public bool HasWhatsApp { get; private set; }

    // Construtor para materialização pelo EF Core e Dapper
    private Contact() { }

    public Contact(Guid userId, string name, string email, string phone, bool hasWhatsApp = false)
    {
        if (userId == Guid.Empty)
            throw new DomainException("O identificador do usuário proprietário é obrigatório.");

        Id = Guid.NewGuid();
        UserId = userId;
        SetName(name);
        SetEmail(email);
        SetPhone(phone);
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = null;
        IsActive = true;
        HasWhatsApp = hasWhatsApp;
    }

    public void Update(string name, string email, string phone, bool? isActive = null, bool? hasWhatsApp = null)
    {
        SetName(name);
        SetEmail(email);
        SetPhone(phone);

        if (isActive.HasValue)
        {
            IsActive = isActive.Value;
        }

        if (hasWhatsApp.HasValue)
        {
            HasWhatsApp = hasWhatsApp.Value;
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive) return;

        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public static string NormalizeEmail(string? email)
        => string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToLowerInvariant();

    public static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        var digits = NonDigitRegex().Replace(phone, string.Empty);

        // Remove prefixo DDI 55 quando informado (ex: +55 11 98765-4321 -> 11987654321)
        if ((digits.Length == 12 || digits.Length == 13) && digits.StartsWith("55", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        return digits;
    }

    private void SetName(string name)
    {
        var normalized = name?.Trim() ?? string.Empty;
        if (normalized.Length < 3)
            throw new DomainException("O nome do contato deve possuir pelo menos 3 caracteres.");

        Name = normalized;
    }

    private void SetEmail(string email)
    {
        var normalized = NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new DomainException("O e-mail do contato é obrigatório.");

        Email = normalized;
    }

    private void SetPhone(string phone)
    {
        var normalized = NormalizePhone(phone);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new DomainException("O telefone do contato é obrigatório.");

        Phone = normalized;
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigitRegex();
}
