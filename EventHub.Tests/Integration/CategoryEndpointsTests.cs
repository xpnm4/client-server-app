using System.Net;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class CategoryEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task CategoryCrud_Works()
    {
        var create = await Client.PostAsJsonAsync("/categories", new CategoryRequest { Name = " Conferences " });
        var created = await create.Content.ReadFromJsonAsync<CategoryDto>();
        var put = await Client.PutAsJsonAsync($"/categories/{created!.Id}", new CategoryRequest { Name = "Big conferences" });
        var one = await Client.GetFromJsonAsync<CategoryDto>($"/categories/{created.Id}");
        var all = await Client.GetFromJsonAsync<List<CategoryDto>>("/categories");
        var delete = await Client.DeleteAsync($"/categories/{created.Id}");
        var missing = await Client.GetAsync($"/categories/{created.Id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal("Conferences", created.Name);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal("Big conferences", one!.Name);
        Assert.Equal(3, all!.Count);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_WithDuplicateName_ReturnsConflict()
    {
        var response = await Client.PostAsJsonAsync("/categories", new CategoryRequest { Name = "meetups" });
        var rename = await Client.PutAsJsonAsync("/categories/2", new CategoryRequest { Name = "Meetups" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, rename.StatusCode);
        Assert.Equal(2, await Factory.ExecuteDbContextAsync(db => db.Categories.CountAsync()));
    }

    [Fact]
    public async Task CreateCategory_WithEmptyName_ReturnsBadRequest()
    {
        var response = await Client.PostAsJsonAsync("/categories", new { name = "" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_WithEvents_ReturnsConflictAndKeepsData()
    {
        await SeedEventAsync();

        var response = await Client.DeleteAsync("/categories/1");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        var category = await Client.GetFromJsonAsync<CategoryDto>("/categories/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Resource conflict", problem!.Title);
        Assert.Equal(1, category!.EventCount);
    }

    [Fact]
    public async Task UpdateOrDeleteMissingCategory_ReturnsNotFound()
    {
        var put = await Client.PutAsJsonAsync("/categories/999", new CategoryRequest { Name = "X" });
        var delete = await Client.DeleteAsync("/categories/999");

        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }
}
