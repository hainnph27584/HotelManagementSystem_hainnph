using System.Security.Claims;
using HotelSystem.Shared.DTOs.Auth;
using HotelSystem.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace HotelSystem.Web.Controllers;

public class AccountController : Controller
{
    private readonly HotelApiClient _apiClient;

    public AccountController(HotelApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginRequestDto());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginRequestDto model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (data, error) = await _apiClient.LoginAsync(model);
        if (data is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đăng nhập thất bại.");
            return View(model);
        }

        await SignInCookieAsync(data);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterRequestDto());
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterRequestDto model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (data, error) = await _apiClient.RegisterAsync(model);
        if (data is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đăng ký thất bại.");
            return View(model);
        }

        await SignInCookieAsync(data);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInCookieAsync(AuthResponseDto auth)
    {
        var claims = new List<Claim>
        {
            new("UserId", auth.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, auth.UserId.ToString()),
            new("FullName", auth.FullName),
            new(ClaimTypes.Name, auth.FullName),
            new("Email", auth.Email),
            new(ClaimTypes.Email, auth.Email),
            new("Role", auth.Role),
            new(ClaimTypes.Role, auth.Role),
            new("JwtToken", auth.Token)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = auth.ExpiresAt
            });
    }
}
