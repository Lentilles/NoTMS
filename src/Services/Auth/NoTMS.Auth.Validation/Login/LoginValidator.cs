using FluentValidation;

namespace NoTMS.Auth.Validation.Login;

public sealed class LoginValidator<T> : AbstractValidator<T> where T : ILoginRequest
{
    public LoginValidator()
    {
        RuleFor(request => request.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(256)
            .Must(email => !email.Contains('\0'))
            .EmailAddress();
        RuleFor(request => request.Password).NotEmpty().MaximumLength(1024);
    }
}
