using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;
using Microsoft.AspNetCore.Mvc;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;

namespace LinkTracker.Bot.Controllers;

[ApiController]
[Route("updates")]
public class UpdatesController(ITelegramBotClient botClient, ILogger<UpdatesController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] LinkUpdate update)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                logger.LogWarning("Invalid model state for update");

                var errorResponse = new ApiErrorResponse { Description = "Validation failed", Code = "VALIDATION_ERROR", };

                return BadRequest(errorResponse);
            }

            logger.LogInformation("Received update from Scrapper: {@Update}", new { update.Id, update.Url, update.Description, ChatIds = update.TgChatIds });

            foreach (var chatId in update.TgChatIds)
            {
                var message = BuildUpdateMessage(update);

                await botClient.SendMessage(
                    chatId: chatId,
                    text: message,
                    parseMode: ParseMode.Html,
                    cancellationToken: HttpContext.RequestAborted);

                logger.LogDebug("Sent update to chat {ChatId}", chatId);
            }

            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing update {UpdateId}", update.Id);

            var errorResponse = new ApiErrorResponse { Description = "Failed to process update", Code = "INTERNAL_ERROR", ExceptionMessage = "Internal server error" };

            return BadRequest(errorResponse);
        }
    }

    private static string BuildUpdateMessage(LinkUpdate update)
    {
        return $"Обновление на отслеживаемом ресурсе\n\n" +
               $"Ссылка: <a href=\"{update.Url}\">{update.Url}</a>\n";
    }
}