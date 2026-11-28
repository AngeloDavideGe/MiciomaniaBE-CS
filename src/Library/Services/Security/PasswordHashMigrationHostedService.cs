using Data.ApplicationDbContext;
using Library.Service.Security;
using Microsoft.EntityFrameworkCore;
using UserModels;

namespace Library.Service.Security;

public sealed class PasswordHashMigrationHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PasswordHashMigrationHostedService> _logger;

    public PasswordHashMigrationHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<PasswordHashMigrationHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
        AppDbContext context =
            scope.ServiceProvider.GetRequiredService<AppDbContext>();

        List<User> users = await context.Users.ToListAsync(cancellationToken);
        int migratedCount = 0;

        foreach (User user in users)
        {
            if (
                !string.IsNullOrEmpty(user.password) &&
                !PasswordHasher.IsHashed(user.password)
            )
            {
                user.password = PasswordHasher.Hash(user.password);
                migratedCount++;
            }
        }

        if (migratedCount > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Migrated {Count} plaintext account passwords to hashes",
                migratedCount
            );
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
