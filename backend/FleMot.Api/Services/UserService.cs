using System.Security.Claims;

using FleMot.Api.DataAccess;
using FleMot.Api.Exceptions;
using FleMot.Api.Models.DTOs;
using FleMot.Api.Models.Entites;

namespace FleMot.Api.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    
    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<User> RegisterOrGetUserAsync(ClaimsPrincipal userPrincipal, RegisterRequest? request)
    {
        string? authId = userPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(authId)) throw new UserNotFoundException("Unknown");

        User? existingUser = await _userRepository.GetByAuthIdAsync(authId);
        if (existingUser != null)
        {
            return existingUser; 
        }

        // try to get first and last name from token or request body
        string? tokenName = userPrincipal.FindFirstValue("name"); 
        string firstName = string.Empty;
        string lastName = string.Empty;

        if (!string.IsNullOrEmpty(tokenName))
        {
            string[] nameParts = tokenName.Split(' ', 2);
            firstName = nameParts[0];
            lastName = nameParts.Length > 1 ? nameParts[1] : "";
        }
        
        if (string.IsNullOrEmpty(firstName) && request != null)
        {
            firstName = request.FirstName ?? string.Empty;
            lastName = request.LastName ?? string.Empty;
        }


        User newUser = new User
        {
            AuthId = authId,
            FirstName = firstName,
            LastName = lastName,
            Role = "standard",
            WordCount = 0,
            OriginalLanguage = "English",
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.CreateAsync(newUser);
        return newUser;
    }
    
    public async Task UpdateUserLanguageAsync(string authId, string language)
    {
        User? user = await _userRepository.GetByAuthIdAsync(authId); 
        if (user == null || user.Id == null)
        {
            throw new UserNotFoundException(authId);
        }

        await _userRepository.UpdateLanguageAsync(user.Id, language);
    }
}