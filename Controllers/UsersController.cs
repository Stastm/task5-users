using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Task5Users.Data;

namespace Task5Users.Controllers;

// IMPORTANT: every action here needs a signed-in, non-blocked user (checked in Program.cs)
[Authorize]
public class UsersController(AppDbContext db) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Block(int[]? ids)
    {
        if (ids is not { Length: > 0 }) return NothingSelected();
        var n = await db.Users.Where(u => ids.Contains(u.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsBlocked, true));
        return Done($"Blocked users: {n}.");
    }

    [HttpPost]
    public async Task<IActionResult> Unblock(int[]? ids)
    {
        if (ids is not { Length: > 0 }) return NothingSelected();
        var n = await db.Users.Where(u => ids.Contains(u.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsBlocked, false));
        return Done($"Unblocked users: {n}.");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int[]? ids)
    {
        if (ids is not { Length: > 0 }) return NothingSelected();
        // NOTA BENE: rows are really deleted, not marked
        var n = await db.Users.Where(u => ids.Contains(u.Id)).ExecuteDeleteAsync();
        return Done($"Deleted users: {n}.");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteUnverified()
    {
        // NOTE: blocked users show the status "Blocked", so they are not touched here
        var n = await db.Users.Where(u => u.EmailVerifiedAt == null && !u.IsBlocked)
            .ExecuteDeleteAsync();
        return Done($"Deleted unverified users: {n}.");
    }

    private IActionResult Done(string message)
    {
        TempData["Status"] = message;
        return RedirectToAction("Index", "Home");
    }

    private IActionResult NothingSelected()
    {
        TempData["Error"] = "Select at least one user first.";
        return RedirectToAction("Index", "Home");
    }
}