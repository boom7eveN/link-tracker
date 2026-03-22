using System.Net.Http.Json;
using System.Text.Json;
using LinkTracker.Bot.Configuration;
using LinkTracker.Bot.Exceptions;
using LinkTracker.Shared.ApiModels;
using Microsoft.Extensions.Options;

namespace LinkTracker.Bot.Clients;

public class ScrapperApiClient : IScrapperApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ScrapperApiClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ScrapperApiClient(HttpClient httpClient, IOptions<ScrapperApiConfiguration> options, ILogger<ScrapperApiClient> logger)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(options.Value.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(options.Value.TimeoutSeconds);
        _logger = logger;
    }

    public async Task RegisterChatAsync(long id, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsync($"/tg-chat/{id}", null, cancellationToken);
        await EnsureSuccessWithLogAsync(response, "RegisterChat", new { ChatId = id });
    }

    public async Task<ListLinksResponse> GetLinksAsync(long chatId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/links");
        request.Headers.Add("Tg-Chat-Id", chatId.ToString());

        var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessWithLogAsync(response, "GetLinks", new { ChatId = chatId });

        return await response.Content.ReadFromJsonAsync<ListLinksResponse>(_jsonOptions, cancellationToken)
               ?? new ListLinksResponse();
    }

    public async Task<LinkResponse> AddLinkAsync(long chatId, AddLinkRequest request, CancellationToken cancellationToken = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/links");
        httpRequest.Headers.Add("Tg-Chat-Id", chatId.ToString());
        httpRequest.Content = JsonContent.Create(request, options: _jsonOptions);

        var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessWithLogAsync(response, "AddLink", new { ChatId = chatId, request.Link, request.Tags });

        return await response.Content.ReadFromJsonAsync<LinkResponse>(_jsonOptions, cancellationToken)
               ?? throw new InvalidOperationException("Failed to deserialize response");
    }

    public async Task<LinkResponse> RemoveLinkAsync(long chatId, RemoveLinkRequest request, CancellationToken cancellationToken = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Delete, "/links");
        httpRequest.Headers.Add("Tg-Chat-Id", chatId.ToString());
        httpRequest.Content = JsonContent.Create(request, options: _jsonOptions);

        var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessWithLogAsync(response, "RemoveLink", new { ChatId = chatId, request.Link });

        return await response.Content.ReadFromJsonAsync<LinkResponse>(_jsonOptions, cancellationToken)
               ?? throw new InvalidOperationException("Failed to deserialize response");
    }

    public async Task DeleteChatAsync(long id, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.DeleteAsync($"/tg-chat/{id}", cancellationToken);
        await EnsureSuccessWithLogAsync(response, "DeleteChat", new { ChatId = id });
    }

    private async Task EnsureSuccessWithLogAsync(HttpResponseMessage response, string operation, object details)
    {
        if (response.IsSuccessStatusCode)
            return;

        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(_jsonOptions);

        _logger.LogError("Scrapper API error. Operation: {Operation}, StatusCode: {StatusCode}, Details: {@Details}, ErrorResponse: {@ErrorResponse}",
            operation, response.StatusCode, details, errorResponse);

        throw new ScrapperApiException(
            response.StatusCode,
            $"Scrapper API returned {response.StatusCode}");
    }
}
