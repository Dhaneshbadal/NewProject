namespace REPL.Application.Common.Security;

public interface ITokenService
{
    string CreateToken(
        Guid userId,
        string username,
        string role);
}