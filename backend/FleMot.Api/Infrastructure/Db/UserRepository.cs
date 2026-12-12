using FleMot.Api.Features.Users;

using Microsoft.EntityFrameworkCore;

namespace FleMot.Api.Infrastructure.Db;

public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<User?> FindByFirebaseUidAsync(string firebaseUid, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.FirebaseUid == firebaseUid, cancellationToken);

    public void Add(User user) => dbContext.Users.Add(user);
}
