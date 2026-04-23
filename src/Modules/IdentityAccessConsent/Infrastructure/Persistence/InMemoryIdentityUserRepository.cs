using System.Collections.Concurrent;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Persistence;

public sealed class InMemoryIdentityUserRepository : IIdentityUserRepository
{
    private readonly ConcurrentDictionary<string, IdentityUser> _usersById = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _userIdsByUsername = new(StringComparer.OrdinalIgnoreCase);

    public Task AddAsync(IdentityUser user, CancellationToken cancellationToken)
    {
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        if (!_usersById.TryAdd(user.UserId, user))
        {
            throw new InvalidOperationException("User id already exists.");
        }

        if (!_userIdsByUsername.TryAdd(user.Username, user.UserId))
        {
            _usersById.TryRemove(user.UserId, out _);
            throw new InvalidOperationException("Username already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<IdentityUser?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
    {
        _usersById.TryGetValue(userId, out var user);
        return Task.FromResult(user);
    }

    public Task<IdentityUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        if (!_userIdsByUsername.TryGetValue(username.Trim().ToLowerInvariant(), out var userId))
        {
            return Task.FromResult<IdentityUser?>(null);
        }

        _usersById.TryGetValue(userId, out var user);
        return Task.FromResult(user);
    }

    public Task UpdateAsync(IdentityUser user, CancellationToken cancellationToken)
    {
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        _usersById[user.UserId] = user;
        _userIdsByUsername[user.Username] = user.UserId;
        return Task.CompletedTask;
    }
}
