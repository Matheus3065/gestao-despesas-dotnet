using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestaoDespesas.Api.Data;
using GestaoDespesas.Api.DTOs;
using GestaoDespesas.Api.Models;

namespace GestaoDespesas.Api.Controllers;

// Manages the monthly spending budget of the authenticated user.
// Route: /api/budgets/{year}/{month}
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BudgetsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public BudgetsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId()
    {
        return User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new UnauthorizedAccessException();
    }

    // Returns an error message when the period is invalid, or null when it is valid
    private static string? ValidatePeriod(int year, int month)
    {
        if (month < 1 || month > 12) return "Month must be between 1 and 12.";
        if (year < 2000 || year > 2100) return "Year is out of the supported range.";
        return null;
    }

    // GET /api/budgets/{year}/{month}
    [HttpGet("{year:int}/{month:int}")]
    public async Task<ActionResult<BudgetDto>> GetBudget(int year, int month)
    {
        var error = ValidatePeriod(year, month);
        if (error is not null) return BadRequest(error);

        var userId = GetUserId();

        var budget = await _context.MonthlyBudgets
            .Where(b => b.UserId == userId && b.Year == year && b.Month == month)
            .Select(b => new BudgetDto { Year = b.Year, Month = b.Month, Amount = b.Amount })
            .FirstOrDefaultAsync();

        if (budget is null)
        {
            return NotFound();
        }

        return Ok(budget);
    }

    // PUT /api/budgets/{year}/{month}
    // "Upsert": creates the budget if none exists for that month,
    // otherwise updates the existing one. Calling it twice never creates duplicates.
    [HttpPut("{year:int}/{month:int}")]
    public async Task<ActionResult<BudgetDto>> SetBudget(
        int year, int month, SetBudgetDto request)
    {
        var error = ValidatePeriod(year, month);
        if (error is not null) return BadRequest(error);

        if (request.Amount <= 0)
        {
            return BadRequest("Amount must be greater than zero.");
        }

        var userId = GetUserId();

        var budget = await _context.MonthlyBudgets
            .FirstOrDefaultAsync(b => b.UserId == userId && b.Year == year && b.Month == month);

        if (budget is null)
        {
            budget = new MonthlyBudget
            {
                UserId = userId,
                Year = year,
                Month = month,
                Amount = request.Amount
            };
            _context.MonthlyBudgets.Add(budget);
        }
        else
        {
            budget.Amount = request.Amount;
        }

        await _context.SaveChangesAsync();

        return Ok(new BudgetDto { Year = budget.Year, Month = budget.Month, Amount = budget.Amount });
    }

    // DELETE /api/budgets/{year}/{month}
    [HttpDelete("{year:int}/{month:int}")]
    public async Task<IActionResult> DeleteBudget(int year, int month)
    {
        var error = ValidatePeriod(year, month);
        if (error is not null) return BadRequest(error);

        var userId = GetUserId();

        var budget = await _context.MonthlyBudgets
            .FirstOrDefaultAsync(b => b.UserId == userId && b.Year == year && b.Month == month);

        if (budget is null)
        {
            return NotFound();
        }

        _context.MonthlyBudgets.Remove(budget);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}