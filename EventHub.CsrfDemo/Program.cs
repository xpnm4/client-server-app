using Microsoft.AspNetCore.Authentication.Cookies;

namespace EventHub.CsrfDemo;

public sealed class DemoProgram
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var attacker = builder.Configuration.GetValue<bool>("Attacker");
        builder.WebHost.UseUrls(attacker ? "http://127.0.0.1:5191" : "http://127.0.0.1:5190");
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Services.AddControllersWithViews();
        builder.Services.AddSingleton<DemoRegistrations>();
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "EventHub.CsrfDemo.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
            });
        builder.Services.AddAuthorization();
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-Token";
            options.Cookie.Name = "EventHub.CsrfDemo.Antiforgery";
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

        var app = builder.Build();
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("The intentionally vulnerable CSRF demo is for Development only.");

        if (attacker)
        {
            app.MapGet("/", () => Results.Content("""
                <!doctype html><html lang="uk"><meta charset="utf-8">
                <title>Підроблені форми</title>
                <body style="font:20px/1.6 system-ui;max-width:850px;margin:3rem auto">
                <h1>Стороння сторінка: «Отримати подарунок»</h1>
                <p>Спочатку увійдіть у локальну лабораторію на порту 5190.</p>
                <p>Обидві кнопки надсилають POST на сайт лабораторії без CSRF-токена.</p>
                <form method="post" action="http://127.0.0.1:5190/unsafe/register">
                <button>Подарунок: незахищений обробник</button></form>
                <form method="post" action="http://127.0.0.1:5190/safe/register">
                <button>Подарунок: захищений обробник</button></form>
                <p>Це різні origins одного site: SameSite=Strict не блокує ці форми.</p>
                </body></html>
                """, "text/html; charset=utf-8"));
        }
        else
        {
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
        }

        app.Run();
    }
}
