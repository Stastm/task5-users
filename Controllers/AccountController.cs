using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Task5Users.Data;
using Task5Users.Helpers;
using Task5Users.Models;
using Task5Users.Services;

namespace Task5Users.Controllers;

public class AccountController(AppDbContext db, EmailQueue emailQueue) : Controller
{
    private readonly PasswordHasher<Models.User> hasher = new();

    [HttpGet]
    public IActionResult Register() => View(new RegisterModel());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new Models.User
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            VerificationToken = IdHelper.GetUniqIdValue()
        };
        // IMPORTANT: only the hash is stored, never the password itself
        user.PasswordHash = hasher.HashPassword(user, model.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        // NOTA BENE: no "does this e-mail exist" query; the unique index rejects duplicates
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "users_email_unique" })
        {
            ModelState.AddModelError(nameof(model.Email), "This e-mail is already registered.");
            return View(model);
        }

        // IMPORTANT: the e-mail is only queued here and sent later in the background
        var link = Url.Action(nameof(Verify), "Account", new { token = user.VerificationToken }, Request.Scheme);
        emailQueue.Enqueue(new EmailMessage(user.Email, "Confirm your e-mail",
            $"Hello, {user.Name}!\n\nTo confirm your e-mail, open this link:\n{link}"));

        TempData["Status"] = "Registration successful. A confirmation e-mail has been sent. You can sign in now.";
        return RedirectToAction(nameof(Login));
    }

    // NOTE: opened from the e-mail, the user may be signed out, so no [Authorize] here
    [HttpGet]
    public async Task<IActionResult> Verify(string? token)
    {
        var user = string.IsNullOrEmpty(token)
            ? null
            : await db.Users.FirstOrDefaultAsync(u => u.VerificationToken == token);
        if (user is null) return View(false);

        // NOTA BENE: a blocked user stays blocked, the status is calculated from both fields
        user.EmailVerifiedAt = DateTime.UtcNow;
        user.VerificationToken = null;
        await db.SaveChangesAsync();
        return View(true);
    }

    [HttpGet]
    public IActionResult Login() => View(new LoginModel());

    [HttpPost]
    public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim().ToLower();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password)
            == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Wrong e-mail or password.");
            return View(model);
        }

        // IMPORTANT: a blocked user must not be able to sign in
        if (user.IsBlocked)
        {
            ModelState.AddModelError("", "Your account is blocked.");
            return View(model);
        }

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        // NOTE: the cookie keeps only the user id
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
