using LinkTracker.Scrapper.Models;
using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Shared.ApiModels;
using Microsoft.AspNetCore.Mvc;

namespace LinkTracker.Scrapper.Controllers;

[ApiController]
[Route("links")]
public class LinksController(ILinkRepository linkRepository, ILogger<LinksController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ListLinksResponse>> GetLinks([FromHeader(Name = "Tg-Chat-Id")] long chatId)
    {
        try
        {
            var exists = await linkRepository.ChatExistsAsync(chatId);

            if (!exists)
            {
                var error = new ApiErrorResponse { Description = "Chat not found", Code = "404", ExceptionMessage = $"Chat with id {chatId} does not exist" };
                return NotFound(error);
            }

            var linkEntities = await linkRepository.GetChatLinksAsync(chatId);
            var linkResponses = linkEntities.Select(e =>
            {
                var model = e.ToModel(chatId);
                return new LinkResponse { Id = model.Id, Url = model.Url, Tags = model.Tags, Filters = model.Filters };
            }).ToArray();

            var response = new ListLinksResponse { Links = linkResponses, Size = linkResponses.Length };

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting links for chat {ChatId}", chatId);

            var error = new ApiErrorResponse { Description = "Internal server error", Code = "500", ExceptionMessage = "Internal server error" };
            return StatusCode(500, error);
        }
    }

    [HttpPost]
    public async Task<ActionResult<LinkResponse>> AddLink(
        [FromHeader(Name = "Tg-Chat-Id")] long chatId,
        [FromBody] AddLinkRequest request)
    {
        try
        {
            var exists = await linkRepository.ChatExistsAsync(chatId);

            if (!exists)
            {
                var error = new ApiErrorResponse
                {
                    Description = "Chat not found",
                    Code = "404",
                    ExceptionMessage = $"Chat with id {chatId} does not exist"
                };
                return NotFound(error);
            }

            var linkEntity = await linkRepository.AddLinkToChatAsync(chatId, request.Link, request.Tags);

            if (linkEntity == null)
            {
                var error = new ApiErrorResponse { Description = "Link already tracked", Code = "409", ExceptionMessage = $"Link {request.Link} is already being tracked" };
                return Conflict(error);
            }

            logger.LogInformation("Added link {Url} to chat {ChatId} with tags {@Tags}",
                request.Link, chatId, request.Tags);

            var model = linkEntity.ToModel(chatId);
            var response = new LinkResponse { Id = model.Id, Url = model.Url, Tags = model.Tags, Filters = request.Filters };

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding link for chat {ChatId}", chatId);

            var error = new ApiErrorResponse { Description = "Internal server error", Code = "500", ExceptionMessage = "Internal server error" };
            return StatusCode(500, error);
        }
    }

    [HttpDelete]
    public async Task<ActionResult<LinkResponse>> RemoveLink(
        [FromHeader(Name = "Tg-Chat-Id")] long chatId,
        [FromBody] RemoveLinkRequest request)
    {
        try
        {
            var exists = await linkRepository.ChatExistsAsync(chatId);

            if (!exists)
            {
                var error = new ApiErrorResponse { Description = "Chat not found", Code = "404", ExceptionMessage = $"Chat with id {chatId} does not exist" };
                return NotFound(error);
            }

            var linkEntity = await linkRepository.RemoveLinkFromChatAsync(chatId, request.Link);

            if (linkEntity == null)
            {
                var error = new ApiErrorResponse { Description = "Link not found", Code = "404", ExceptionMessage = $"Link {request.Link} not found for chat {chatId}" };
                return NotFound(error);
            }

            logger.LogInformation("Removed link {Url} from chat {ChatId}", request.Link, chatId);

            var model = linkEntity.ToModel(chatId);
            var response = new LinkResponse { Id = model.Id, Url = model.Url, Tags = model.Tags, Filters = model.Filters };

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing link for chat {ChatId}", chatId);

            var error = new ApiErrorResponse { Description = "Internal server error", Code = "500", ExceptionMessage = "Internal server error" };
            return StatusCode(500, error);
        }
    }
}
