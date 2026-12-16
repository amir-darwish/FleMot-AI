namespace FleMot.Api.Features.Users;

public sealed class User
{
    public Guid Id { get; private set; }
    public string FirebaseUid { get; private set; }
    public Plan Plan { get; private set; }
    public string LearningLanguage { get; private set; }
    public string TranslationLanguage { get; private set; }
    public DateTime CreatedAt { get; private set; }
    
    // Parameter names match the property names, so EF Core also uses this constructor when it reads a row.
    public User(string firebaseUid, string learningLanguage, string translationLanguage)
    {
        Id = Guid.CreateVersion7();
        FirebaseUid = firebaseUid;
        Plan = Plan.Standard;
        LearningLanguage = learningLanguage;
        TranslationLanguage = translationLanguage;
        CreatedAt = DateTime.UtcNow;
    }

    public void ChangeLanguages(string learningLanguage, string translationLanguage)
    {
        LearningLanguage = learningLanguage;
        TranslationLanguage = translationLanguage;
    }
}
