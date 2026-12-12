namespace FleMot.Api.Features.Users;

public interface IUserRepository
{
    Task<User?> FindByFirebaseUidAsync(string firebaseUid, CancellationToken cancellationToken);

    // Only tracks the user. The service commits through IUnitOfWork (ADR 0001).
    void Add(User user);
}
