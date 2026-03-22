using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Shared.ApiModels;
using Microsoft.AspNetCore.Mvc;

namespace LinkTracker.Scrapper.Controllers;

[ApiController]
[Route("tg-chat")]
public class TgChatController(ILinkRepository linkRepository, ILogger<TgChatController> logger) : ControllerBase
{
    [HttpPost("{id}")]
    public async Task<IActionResult> RegisterChat(long id)
    {
        try
        {
            var exists = await linkRepository.ChatExistsAsync(id);

            if (exists)
            {
                var error = new ApiErrorResponse { Description = "Chat already exists", Code = "409", ExceptionMessage = $"Chat with id {id} already exists" };
                return Conflict(error);
            }

            await linkRepository.AddChatAsync(id);

            logger.LogInformation("Registered chat {ChatId}", id);

            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error registering chat {ChatId}", id);

            var error = new ApiErrorResponse { Description = "Internal server error", Code = "500", ExceptionMessage = "Internal server error" };
            return StatusCode(500, error);
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteChat(long id)
    {
        try
        {
            var exists = await linkRepository.ChatExistsAsync(id);

            if (!exists)
            {
                var error = new ApiErrorResponse { Description = "Chat not found", Code = "404", ExceptionMessage = $"Chat with id {id} does not exist" };
                return NotFound(error);
            }

            await linkRepository.RemoveChatAsync(id);

            logger.LogInformation("Deleted chat {ChatId}", id);

            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting chat {ChatId}", id);

            var error = new ApiErrorResponse { Description = "Internal server error", Code = "500", ExceptionMessage = "Internal server error" };
            return StatusCode(500, error);
        }
    }
}