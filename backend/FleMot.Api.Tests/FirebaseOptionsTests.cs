using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace FleMot.Api.Tests;

public class FirebaseOptionsTests
{
    [Fact]
    public void Startup_WithoutFirebaseProjectId_Fails()
    {
        // Arrange
       using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
           .WithWebHostBuilder(builder =>
           {
               builder.UseSetting("Firebase:ProjectId", "");
               // Valid Postgres setting so that Firebase is the only reason startup can fail.
               builder.UseSetting("Postgres:ConnectionString", "Host=unused");
               builder.UseSetting("Gemini:ApiKey", "unused");
               builder.UseSetting("Postgres:MigrateOnStartUp", "false");
           });

       // Act + Assert
       Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }
}