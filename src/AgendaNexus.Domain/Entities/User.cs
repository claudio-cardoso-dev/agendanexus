using AgendaNexus.Domain.Exceptions;

namespace AgendaNexus.Domain.Entities;

public sealed class User
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Role { get; private set; } = "User";
    public DateTime CreatedAt { get; private set; }

    private User() { }

    public User(string name, string email, string role = "User")
    {
        var normalizedName = name?.Trim() ?? string.Empty;
        if (normalizedName.Length < 3)
            throw new DomainException("O nome do usuário deve possuir pelo menos 3 caracteres.");

        var normalizedEmail = Contact.NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(normalizedEmail))
            throw new DomainException("O e-mail do usuário é obrigatório.");

        Id = Guid.NewGuid();
        Name = normalizedName;
        Email = normalizedEmail;
        Role = string.IsNullOrWhiteSpace(role) ? "User" : role.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("O hash da senha é obrigatório.");

        PasswordHash = passwordHash;
    }
}
