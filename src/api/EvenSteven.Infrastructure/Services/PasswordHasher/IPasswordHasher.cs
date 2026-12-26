namespace EvenSteven.Infrastructure.Services.PasswordHasher;

public interface IPasswordHasher
{
    static abstract Task<string> HashAsync(string rawPassword);
    static abstract Task<bool> VerifyAsync(string rawPassword, string passwordHash);
}
