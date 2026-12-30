using System.Collections.Concurrent;

namespace CodeToClarity.FluentValidation.Api.Repositories;

public sealed class InMemoryCodeToClarityUserRepository : ICodeToClarityUserRepository
{
    private readonly ConcurrentDictionary<string, byte> _emails = new(StringComparer.OrdinalIgnoreCase);
    private int _emailLookupCount;

    public InMemoryCodeToClarityUserRepository()
    {
        _emails.TryAdd("existing@codetoclarity.in", 0);
    }

    public int EmailLookupCount => Volatile.Read(ref _emailLookupCount);

    public void ResetLookupCount() => Interlocked.Exchange(ref _emailLookupCount, 0);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _emailLookupCount);
        return Task.FromResult(_emails.ContainsKey(email));
    }

    public Task RegisterEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _emails.TryAdd(email, 0);
        return Task.CompletedTask;
    }
}
