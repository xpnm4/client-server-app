using System.Net;
using System.Text.Encodings.Web;

namespace EventHub.XssDemo;

public sealed class DemoProgram
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls("http://127.0.0.1:5180");
        builder.Services.AddHttpClient("EventHub", client => client.BaseAddress = new Uri("http://localhost:5294"));

        var app = builder.Build();
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("The intentionally vulnerable XSS demo is for Development only.");

        app.MapGet("/unsafe/{id:int}", (int id, IHttpClientFactory clients, CancellationToken cancellationToken) =>
            RenderCardAsync(id, encode: false, clients, cancellationToken));
        app.MapGet("/safe/{id:int}", (int id, IHttpClientFactory clients, CancellationToken cancellationToken) =>
            RenderCardAsync(id, encode: true, clients, cancellationToken));
        app.Run();
    }

    private static async Task<IResult> RenderCardAsync(int id, bool encode, IHttpClientFactory clients, CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient("EventHub");
        using var response = await client.GetAsync($"/events/{id}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return Results.NotFound("Event not found.");
        response.EnsureSuccessStatusCode();

        var eventItem = await response.Content.ReadFromJsonAsync<EventCard>(cancellationToken);
        var title = eventItem!.Title;
        var description = eventItem.Description ?? string.Empty;
        if (encode)
        {
            title = HtmlEncoder.Default.Encode(title);
            description = HtmlEncoder.Default.Encode(description);
        }

        return Results.Content($"""
            <!doctype html>
            <html lang="uk">
            <meta charset="utf-8">
            <title>EventHub — HTML-картка</title>
            <body style="font: 20px/1.6 system-ui, sans-serif; max-width: 800px; margin: 3rem auto; padding: 0 1rem">
            <p>Картку сформовано на backend. Кодування: {(encode ? "увімкнено" : "вимкнено")}.</p>
            <h1>{title}</h1>
            <div id="description" style="white-space: pre-wrap; overflow-wrap: anywhere">{description}</div>
            </body>
            </html>
            """, "text/html; charset=utf-8");
    }

    private sealed record EventCard(string Title, string? Description);
}
