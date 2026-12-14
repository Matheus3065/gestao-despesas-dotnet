using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestaoDespesas.Api.Data;
using GestaoDespesas.Api.DTOs;

namespace GestaoDespesas.Api.Controllers;

// Provides aggregated data for the user's dashboard.
// Route: /api/dashboard
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId()
    {
        return User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new UnauthorizedAccessException();
    }

    // GET /api/dashboard/summary
    // GET /api/dashboard/summary?year=2026&month=12
    // Returns income, expenses, balance and a per-category breakdown for one month
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        [FromQuery] int? year,
        [FromQuery] int? month)
    {
        var userId = GetUserId();

        // Default to the current month when no period is provided
        var now = DateTime.UtcNow;
        var y = year ?? now.Year;
        var m = month ?? now.Month;

        if (m < 1 || m > 12)
        {
            return BadRequest("Month must be between 1 and 12.");
        }

        if (y < 2000 || y > 2100)
        {
            return BadRequest("Year is out of the supported range.");
        }

        // The period is [start, end): the end is the first day of the NEXT month.
        // Using "< end" instead of "<= last day" works even if dates ever
        // include a time of day.
        var start = new DateTime(y, m, 1);
        var end = start.AddMonths(1);

        // The (decimal?) cast makes Sum return null instead of failing
        // when there are no rows; "?? 0m" then turns that into zero.
        var totalIncome = await _context.Incomes
            .Where(i => i.UserId == userId && i.Date >= start && i.Date < end)
            .SumAsync(i => (decimal?)i.Amount) ?? 0m;

        // Grouping and summing run in SQL (GROUP BY), not in memory
        var byCategory = await _context.Expenses
            .Where(e => e.UserId == userId && e.Date >= start && e.Date < end)
            .GroupBy(e => new { e.CategoryId, CategoryName = e.Category!.Name })
            .Select(g => new
            {
                g.Key.CategoryId,
                g.Key.CategoryName,
                Total = g.Sum(e => e.Amount)
            })
            .OrderByDescending(x => x.Total)
            .ToListAsync();

        var totalExpenses = byCategory.Sum(x => x.Total);

        // The (decimal?) cast lets FirstOrDefault return null when no budget exists,
        // instead of 0, so "no budget" is distinguishable from "budget of zero"

        var budget = await _context.MonthlyBudgets
            .Where(b => b.UserId == userId && b.Year == y && b.Month == m)
            .Select(b => (decimal?)b.Amount)
            .FirstOrDefaultAsync();

        var summary = new DashboardSummaryDto
        {
            Year = y,
            Month = m,
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            Balance = totalIncome - totalExpenses,
            Budget = budget,
            BudgetRemaining = budget - totalExpenses,
            BudgetUsedPercentage = budget.HasValue && budget.Value > 0
            ? Math.Round(totalExpenses / budget.Value * 100, 1)
    : null,
            ExpensesByCategory = byCategory
                .Select(x => new CategoryTotalDto
                {
                    CategoryId = x.CategoryId,
                    CategoryName = x.CategoryName,
                    Total = x.Total,
                    // Guard against division by zero when there are no expenses
                    Percentage = totalExpenses > 0
                        ? Math.Round(x.Total / totalExpenses * 100, 1)
                        : 0
                })
                .ToList()
        };

        return Ok(summary);
    }
}