namespace NoTMS.Auth.Application.Register;

public union UserRegistrationResult(UserRegistered, UserAlreadyExists, UserRegistrationFailed);

public sealed record UserRegistered(Guid UserId);
public sealed record UserAlreadyExists;
public sealed record UserRegistrationFailed;
