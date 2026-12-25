using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestaoDespesas.Api.Data;
using GestaoDespesas.Api.DTOs;

namespace GestaoDespesas.Api.Controllers;

// Endpoints reserved for administrators.
// Roles = "Admin" rejects any authenticated user that is not an admin.
// Route: /api/admin
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{  
     private readonly UserManager<IdentityUser> _userManager;      
     private readonly ApplicationDbContext _context;

    public AdminController(UserManager<IdentityUser> userManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }
    // GET /api/admin/ping
    // Temporary endpoint to verify role-based authorization works
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok("pong");
    }

    // GET /api/admin/users
    // Lists every registered user with their blocked/admin status
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<AdminUserDto>>> GetUsers()
    {
        // One query for all admins, instead of one role lookup per user
        var admins = await _userManager.GetUsersInRoleAsync(IdentitySeeder.AdminRole);
        var adminIds = admins.Select(a => a.Id).ToHashSet();

        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var now = DateTimeOffset.UtcNow;

        var result = users.Select(u => new AdminUserDto
        {
            Id = u.Id,
            Email = u.Email ?? string.Empty,
            // A user is blocked while the lockout end date is in the future
            IsBlocked = u.LockoutEnd.HasValue && u.LockoutEnd > now,
            IsAdmin = adminIds.Contains(u.Id)
        });

        return Ok(result);
    }

    // POST /api/admin/users/{id}/block
    // Blocks a user: they can no longer log in
    [HttpPost("users/{id}/block")]
    public async Task<IActionResult> BlockUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        // Prevents admins from locking themselves (or each other) out of the system
        if (await _userManager.IsInRoleAsync(user, IdentitySeeder.AdminRole))
        {
            return BadRequest("Administrators cannot be blocked.");
        }

        await _userManager.SetLockoutEnabledAsync(user, true);
        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        return NoContent();
    }

    // POST /api/admin/users/{id}/unblock
    [HttpPost("users/{id}/unblock")]
    public async Task<IActionResult> UnblockUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        // A null end date means "not locked"
        await _userManager.SetLockoutEndDateAsync(user, null);

        return NoContent();
    }

    // GET /api/admin/stats
// Returns application-wide usage statistics
[HttpGet("stats")]
public async Task<ActionResult<AdminStatsDto>> GetStats()
{
    var now = DateTimeOffset.UtcNow;

    // Current month window: [first day of this month, first day of next month)
    var monthStart = new DateTime(now.Year, now.Month, 1);
    var monthEnd = monthStart.AddMonths(1);

    var totalUsers = await _userManager.Users.CountAsync();

    var blockedUsers = await _userManager.Users
        .CountAsync(u => u.LockoutEnd != null && u.LockoutEnd > now);

    // Users who recorded an expense OR an income this month.
    // Union removes duplicates, so a user with both is counted once.
    var expenseUserIds = _context.Expenses
        .Where(e => e.Date >= monthStart && e.Date < monthEnd)
        .Select(e => e.UserId);

    var incomeUserIds = _context.Incomes
        .Where(i => i.Date >= monthStart && i.Date < monthEnd)
        .Select(i => i.UserId);

    var activeUsers = await expenseUserIds.Union(incomeUserIds).CountAsync();

    var expensesAmountThisMonth = await _context.Expenses
        .Where(e => e.Date >= monthStart && e.Date < monthEnd)
        .SumAsync(e => (decimal?)e.Amount) ?? 0m;

    var stats = new AdminStatsDto
    {
        TotalUsers = totalUsers,
        BlockedUsers = blockedUsers,
        TotalCategories = await _context.Categories.CountAsync(),
        TotalExpenses = await _context.Expenses.CountAsync(),
        TotalIncomes = await _context.Incomes.CountAsync(),
        ActiveRecurringRules = await _context.RecurringExpenses.CountAsync(r => r.IsActive),
        UsersWithActivityThisMonth = activeUsers,
        ExpensesAmountThisMonth = expensesAmountThisMonth
    };

    return Ok(stats);
}
}