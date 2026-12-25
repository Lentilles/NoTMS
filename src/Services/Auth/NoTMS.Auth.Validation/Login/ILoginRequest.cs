namespace NoTMS.Auth.Validation.Login;

public interface ILoginRequest
{
    string Email { get; }
    string Password { get; }
}
