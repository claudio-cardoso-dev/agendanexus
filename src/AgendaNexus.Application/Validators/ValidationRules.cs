using System.Text.RegularExpressions;
using AgendaNexus.Domain.Entities;

namespace AgendaNexus.Application.Validators;

public static partial class ValidationRules
{
    public const string ContactIdContextKey = "ContactId";
    public const string UserIdContextKey = "UserId";

    private static readonly HashSet<string> ValidBrazilianDdds =
    [
        "11", "12", "13", "14", "15", "16", "17", "18", "19",
        "21", "22", "24", "27", "28",
        "31", "32", "33", "34", "35", "37", "38",
        "41", "42", "43", "44", "45", "46", "47", "48", "49",
        "51", "53", "54", "55",
        "61", "62", "63", "64", "65", "66", "67", "68", "69",
        "71", "73", "74", "75", "77", "79",
        "81", "82", "83", "84", "85", "86", "87", "88", "89",
        "91", "92", "93", "94", "95", "96", "97", "98", "99"
    ];

    public static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "name",
        "email",
        "createdAt",
        "updatedAt",
        "isActive"
    };

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var normalized = Contact.NormalizeEmail(email);
        return normalized.Length <= 254 && EmailRegex().IsMatch(normalized);
    }

    public static bool IsValidBrazilianPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return false;

        var trimmed = phone.Trim();

        // Permite apenas dígitos, espaços, parênteses, hífen e sinal '+' opcional no início
        if (!AllowedPhoneCharsRegex().IsMatch(trimmed))
            return false;

        var digits = Contact.NormalizePhone(trimmed);

        if (digits.Length is not (10 or 11))
            return false;

        var ddd = digits[..2];
        if (!ValidBrazilianDdds.Contains(ddd))
            return false;

        var subscriberNumber = digits[2..];

        // Rejeita números com todos os dígitos repetidos (ex: 999999999)
        if (subscriberNumber.Distinct().Count() == 1)
            return false;

        // Celular (11 dígitos): 9º dígito obrigatório e próximo dígito diferente de 0
        if (digits.Length == 11)
            return subscriberNumber[0] == '9' && subscriberNumber[1] != '0';

        // Fixo (10 dígitos): inicia com dígitos de 2 a 5
        return subscriberNumber[0] is >= '2' and <= '5';
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^\+?[\d\s().-]+$", RegexOptions.Compiled)]
    private static partial Regex AllowedPhoneCharsRegex();
}
