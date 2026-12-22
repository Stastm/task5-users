using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Task5Users.Data;
using Task5Users.Models;

namespace Task5Users.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    // IMPORTANT: only signed-in users can open the user table
    [Authorize]
    public async Task<IActionResult> Index()
    {
        // NOTE: sorted by last login, newest first; users who never logged in go last
        var users = await db.Users.AsNoTracking()
            .OrderBy(u => u.LastLoginAt == null)
            .ThenByDescending(u => u.LastLoginAt)
            .ThenBy(u => u.Id)
            .ToListAsync();
        return View(users);
    }

    // NOTE: page for unexpected errors
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}
