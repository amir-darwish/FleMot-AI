using System.Security.Claims;

using FleMot.Api.Exceptions; 
using FleMot.Api.Models.DTOs;
using FleMot.Api.Models.Entites;
using FleMot.Api.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace FleMot.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PersonalWordsController : ControllerBase
{
    private readonly IWordSaveService _wordSaveService;
    private readonly IWordListService _wordListService;
    public PersonalWordsController(IWordSaveService wordSaveService, IWordListService wordListService)
    {
        _wordSaveService = wordSaveService;
        _wordListService = wordListService;
    }

    [HttpPost]
    public async Task<IActionResult> SaveWord([FromBody] SaveWordRequest request)
    {
        try
        {
            string? authId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (authId is null) return Unauthorized("Token invalide.");

            PersonalWord savedWord = await _wordSaveService.SaveWordAsync(authId, request);
            return Created($"/api/personalwords/{savedWord.Id}", savedWord); // Created
        } catch (UserNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (DuplicateWordException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (SaveLimitExceededException ex)
        {
            return StatusCode(403, new { message = ex.Message });

        }
        catch (Exception)
        {
            return StatusCode(500, "Une erreur interne est survenue.");
        }
    }
    
    [HttpGet]
    public async Task<IActionResult> GetUserWords()
    {
        try
        {
            string? authId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (authId is null) return Unauthorized("Token invalide.");

            List<PersonalWord> words = await _wordListService.GetUserWordListAsync(authId);
            return Ok(words);
        }
        catch (UserNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, "Une erreur interne est survenue.");
        }
    }
    
    [HttpDelete("{wordId}")]
    public async Task<IActionResult> DeleteWord(string wordId)
    {
        try
        {
            string? authId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (authId is null) return Unauthorized("Token invalide.");
            
            await _wordListService.DeleteWordAsync(authId, wordId);
            return NoContent();
        }
        catch (UserNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (WordNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, "Une erreur interne est survenue.");
        }
    }
    
}