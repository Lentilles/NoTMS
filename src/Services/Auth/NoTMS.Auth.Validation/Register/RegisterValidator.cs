using FluentValidation;
using NoTMS.Auth.Validation.Login;

namespace NoTMS.Auth.Validation.Register;

public interface IRegisterRequest : ILoginRequest
{
    string FirstName { get; }
    string LastName { get; }
}

public sealed class RegisterValidator<T> : AbstractValidator<T> where T : IRegisterRequest
{
    public RegisterValidator()
    {
        Include(new LoginValidator<T>());
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100).Must(HasNoNullCharacter);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100).Must(HasNoNullCharacter);
    }

    private static bool HasNoNullCharacter(string? name) => name is null || !name.Contains('\0');
}
