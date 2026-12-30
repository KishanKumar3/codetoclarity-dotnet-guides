namespace CodeToClarity.FluentValidation.Api.Repositories;

public interface ICodeToClarityUserRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
    Task RegisterEmailAsync(string email, CancellationToken cancellationToken = default);
}
