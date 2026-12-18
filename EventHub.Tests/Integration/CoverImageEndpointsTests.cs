using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class CoverImageEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await SignInAsAdminAsync();
    }

    private static readonly byte[] PngBytes = [137, 80, 78, 71, 13, 10, 26, 10, 1, 2, 3];

    private static MultipartFormDataContent CreateCoverRequest(byte[] content, string fileName, string contentType)
    {
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        var request = new MultipartFormDataContent();
        request.Add(fileContent, "cover", fileName);
        return request;
    }

    private Task<string?> GetCoverPathAsync(int eventId) =>
        Factory.ExecuteDbContextAsync(db => db.Events.Where(x => x.Id == eventId).Select(x => x.CoverImagePath).SingleAsync());

    private async Task<EventDetailDto> UploadPngAsync(int eventId)
    {
        using var request = CreateCoverRequest(PngBytes, "event-cover.png", "image/png");
        var response = await Client.PostAsync($"/events/{eventId}/cover", request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EventDetailDto>())!;
    }

    [Fact]
    public async Task UploadCover_WithValidPng_PersistsAndReturnsImage()
    {
        var eventId = await SeedEventAsync();

        var eventItem = await UploadPngAsync(eventId);

        Assert.Equal($"/events/{eventId}/cover", eventItem.CoverImageUrl);
        Assert.Single(Factory.GetUploadedFiles());
        var path = await GetCoverPathAsync(eventId);
        Assert.NotNull(path);
        Assert.NotEqual("event-cover.png", path);
        var coverResponse = await Client.GetAsync(eventItem.CoverImageUrl);
        Assert.Equal(HttpStatusCode.OK, coverResponse.StatusCode);
        Assert.Equal("image/png", coverResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await coverResponse.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task UploadCover_Twice_ReplacesPreviousFile()
    {
        var eventId = await SeedEventAsync();
        await UploadPngAsync(eventId);
        var first = await GetCoverPathAsync(eventId);

        using var request = CreateCoverRequest([255, 216, 255, 1], "photo.jpg", "image/jpeg");
        var response = await Client.PostAsync($"/events/{eventId}/cover", request);
        var second = await GetCoverPathAsync(eventId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(first, second);
        Assert.EndsWith(".jpg", second);
        Assert.Single(Factory.GetUploadedFiles());
    }

    [Theory]
    [InlineData("notes.txt", "text/plain")]
    [InlineData("event-cover.jpg", "image/png")]
    public async Task UploadCover_WithWrongType_ReturnsBadRequestAndWritesNothing(string fileName, string contentType)
    {
        var eventId = await SeedEventAsync();

        using var request = CreateCoverRequest([1, 2, 3], fileName, contentType);
        var response = await Client.PostAsync($"/events/{eventId}/cover", request);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Invalid cover image", problem!.Title);
        Assert.Empty(Factory.GetUploadedFiles());
        Assert.Null(await GetCoverPathAsync(eventId));
    }

    [Fact]
    public async Task UploadCover_WithEmptyOrTooLargeFile_ReturnsBadRequest()
    {
        var eventId = await SeedEventAsync();

        using var empty = CreateCoverRequest([], "empty.png", "image/png");
        using var large = CreateCoverRequest(new byte[5 * 1024 * 1024 + 1], "large.png", "image/png");
        var emptyResponse = await Client.PostAsync($"/events/{eventId}/cover", empty);
        var largeResponse = await Client.PostAsync($"/events/{eventId}/cover", large);

        Assert.Equal(HttpStatusCode.BadRequest, emptyResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, largeResponse.StatusCode);
        Assert.Empty(Factory.GetUploadedFiles());
    }

    [Fact]
    public async Task UploadCover_ForMissingEvent_ReturnsNotFoundAndWritesNothing()
    {
        using var request = CreateCoverRequest(PngBytes, "event-cover.png", "image/png");
        var response = await Client.PostAsync("/events/999999/cover", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(Factory.GetUploadedFiles());
    }

    [Fact]
    public async Task GetCover_WhenEventHasNoCover_ReturnsNotFound()
    {
        var eventId = await SeedEventAsync();
        var response = await Client.GetAsync($"/events/{eventId}/cover");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCover_RemovesFileAndClearsPath()
    {
        var eventId = await SeedEventAsync();
        await UploadPngAsync(eventId);

        var response = await Client.DeleteAsync($"/events/{eventId}/cover");
        var detail = await Client.GetFromJsonAsync<EventDetailDto>($"/events/{eventId}");
        var cover = await Client.GetAsync($"/events/{eventId}/cover");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(Factory.GetUploadedFiles());
        Assert.Null(await GetCoverPathAsync(eventId));
        Assert.Null(detail!.CoverImageUrl);
        Assert.Equal(HttpStatusCode.NotFound, cover.StatusCode);
    }

    [Fact]
    public async Task DeleteCover_ForUnknownEventOrEventWithoutCover_ReturnsNotFound()
    {
        var eventId = await SeedEventAsync();

        var unknown = await Client.DeleteAsync("/events/999999/cover");
        var withoutCover = await Client.DeleteAsync($"/events/{eventId}/cover");

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, withoutCover.StatusCode);
    }

    [Fact]
    public async Task DeleteEvent_RemovesCoverFile()
    {
        var eventId = await SeedEventAsync();
        await UploadPngAsync(eventId);

        var response = await Client.DeleteAsync($"/events/{eventId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(Factory.GetUploadedFiles());
    }
}
