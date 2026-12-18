using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.CsrfDemo.Controllers;

public sealed class DemoController(IAntiforgery antiforgery, DemoRegistrations registrations) : Controller
{
    [HttpGet("/")]
    public IActionResult Index()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        var hidden = $"<input type=\"hidden\" name=\"{tokens.FormFieldName}\" value=\"{HtmlEncoder.Default.Encode(tokens.RequestToken!)}\">";
        var authenticated = User.Identity?.IsAuthenticated == true;
        var body = authenticated
            ? $"""
              <p id="count">Реєстрацій у цьому сеансі: {registrations.Count(User.FindFirstValue(ClaimTypes.NameIdentifier)!)}</p>
              <form method="post" action="/safe/register">{hidden}<button>Зареєструватися безпечно</button></form>
              <p><a href="http://127.0.0.1:5191/">Відкрити сторонню сторінку</a></p>
              """
            : $"""
              <form method="post" action="/login">{hidden}<button>Увійти як навчальний учасник</button></form>
              """;
        return Content($"""
            <!doctype html><html lang="uk"><meta charset="utf-8"><title>EventHub — CSRF</title>
            <body style="font:20px/1.6 system-ui;max-width:850px;margin:3rem auto">
            <h1>EventHub: захист форм</h1>
            <p>Ізольована лабораторія. Вхід імітується; справжніх облікових записів та записів у БД немає.</p>
            {body}</body></html>
            """, "text/html; charset=utf-8");
    }

    [HttpPost("/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login()
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return Redirect("/");
    }

    [Authorize]
    [HttpPost("/unsafe/register")]
    public IActionResult UnsafeRegister() => Register();

    [Authorize]
    [HttpPost("/safe/register")]
    [ValidateAntiForgeryToken]
    public IActionResult SafeRegister() => Register();

    private IActionResult Register()
    {
        var count = registrations.Register(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Content($"Навчальну реєстрацію додано. Усього: {count}. Поверніться на головну сторінку лабораторії.", "text/plain; charset=utf-8");
    }
}
