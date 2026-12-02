using System.ComponentModel.DataAnnotations;

namespace FleMot.Api.Shared.Auth;


public sealed class FirebaseOptions
{
    public const string SectionName = "Firebase";
    
    [Required]
    public string ProjectId { get; init; } = string.Empty;
}