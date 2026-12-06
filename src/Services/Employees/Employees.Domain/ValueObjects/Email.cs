using Employees.Domain.Exceptions;

namespace Employees.Domain.ValueObjects;

// The email "box": it only accepts a valid email.
// If you have an Email, the text inside is always valid and clean.
public sealed record Email
{
    public const int MaxLength = 200;

    public string Value { get; }

    // private: nobody can do "new Email(...)" from outside. They must use Create.
    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Email is required.");

        var cleaned = value.Trim().ToLowerInvariant();

        if (cleaned.Length > MaxLength)
            throw new DomainException($"Email must be {MaxLength} characters or fewer.");

        var at = cleaned.IndexOf('@');
        if (at <= 0 || at != cleaned.LastIndexOf('@') || at == cleaned.Length - 1)
            throw new DomainException($"'{value}' is not a valid email.");

        return new Email(cleaned);
    }

    public override string ToString() => Value;
}
