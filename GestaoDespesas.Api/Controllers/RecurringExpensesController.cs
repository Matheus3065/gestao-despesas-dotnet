using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestaoDespesas.Api.Data;
using GestaoDespesas.Api.DTOs;
using GestaoDespesas.Api.Models;
using GestaoDespesas.Api.Services;

namespace GestaoDespesas.Api.Controllers;

// Manages recurring expense rules for the authenticated user.
// Route: /api/recurringexpenses
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RecurringExpensesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly RecurringExpenseService _service;

    public RecurringExpensesController(ApplicationDbContext context, RecurringExpenseService service)
    {
        _context = context;
        _service = service;
    }

    private string GetUserId()
    {
        return User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new UnauthorizedAccessException();
    }

    // GET /api/recurringexpenses
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RecurringExpenseDto>>> GetRecurringExpenses()
    {
        var userId = GetUserId();

        var rules = await _context.RecurringExpenses
            .Where(r => r.UserId == userId)
            .Include(r => r.Category)
            .OrderBy(r => r.Description)
            .Select(r => new RecurringExpenseDto
            {
                Id = r.Id,
                Description = r.Description,
                Amount = r.Amount,
                CategoryId = r.CategoryId,
                CategoryName = r.Category != null ? r.Category.Name : string.Empty,
                Frequency = r.Frequency,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                LastGeneratedDate = r.LastGeneratedDate,
                IsActive = r.IsActive
            })
            .ToListAsync();

        return Ok(rules);
    }

    // GET /api/recurringexpenses/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<RecurringExpenseDto>> GetRecurringExpense(int id)
    {
        var userId = GetUserId();

        var rule = await _context.RecurringExpenses
            .Where(r => r.Id == id && r.UserId == userId)
            .Include(r => r.Category)
            .Select(r => new RecurringExpenseDto
            {
                Id = r.Id,
                Description = r.Description,
                Amount = r.Amount,
                CategoryId = r.CategoryId,
                CategoryName = r.Category != null ? r.Category.Name : string.Empty,
                Frequency = r.Frequency,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                LastGeneratedDate = r.LastGeneratedDate,
                IsActive = r.IsActive
            })
            .FirstOrDefaultAsync();

        if (rule is null)
        {
            return NotFound();
        }

        return Ok(rule);
    }

    // POST /api/recurringexpenses
    [HttpPost]
    public async Task<ActionResult<RecurringExpenseDto>> CreateRecurringExpense(
        CreateRecurringExpenseDto request)
    {
        var userId = GetUserId();

        // The category must exist and belong to the authenticated user
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.UserId == userId);

        if (category is null)
        {
            return BadRequest("Invalid category.");
        }

        // An end date before the start date would make the rule useless
        if (request.EndDate.HasValue && request.EndDate.Value < request.StartDate)
        {
            return BadRequest("End date cannot be before start date.");
        }

        var rule = new RecurringExpense
        {
            Description = request.Description,
            Amount = request.Amount,
            CategoryId = request.CategoryId,
            Frequency = request.Frequency,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsActive = request.IsActive,
            UserId = userId
        };

        _context.RecurringExpenses.Add(rule);
        await _context.SaveChangesAsync();

        var result = new RecurringExpenseDto
        {
            Id = rule.Id,
            Description = rule.Description,
            Amount = rule.Amount,
            CategoryId = rule.CategoryId,
            CategoryName = category.Name,
            Frequency = rule.Frequency,
            StartDate = rule.StartDate,
            EndDate = rule.EndDate,
            LastGeneratedDate = rule.LastGeneratedDate,
            IsActive = rule.IsActive
        };

        return CreatedAtAction(nameof(GetRecurringExpense), new { id = rule.Id }, result);
    }

    // PUT /api/recurringexpenses/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRecurringExpense(
        int id, CreateRecurringExpenseDto request)
    {
        var userId = GetUserId();

        var rule = await _context.RecurringExpenses
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (rule is null)
        {
            return NotFound();
        }

        var categoryExists = await _context.Categories
            .AnyAsync(c => c.Id == request.CategoryId && c.UserId == userId);

        if (!categoryExists)
        {
            return BadRequest("Invalid category.");
        }

        if (request.EndDate.HasValue && request.EndDate.Value < request.StartDate)
        {
            return BadRequest("End date cannot be before start date.");
        }

        rule.Description = request.Description;
        rule.Amount = request.Amount;
        rule.CategoryId = request.CategoryId;
        rule.Frequency = request.Frequency;
        rule.StartDate = request.StartDate;
        rule.EndDate = request.EndDate;
        rule.IsActive = request.IsActive;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // POST /api/recurringexpenses/generate
// Creates all missing expenses (up to today) from the user's active rules.
// Safe to call multiple times: already generated occurrences are skipped.
[HttpPost("generate")]
public async Task<IActionResult> Generate()
{
    var created = await _service.GenerateDueExpensesAsync(GetUserId(), DateTime.UtcNow);

    return Ok(new { ExpensesCreated = created });
}

    // DELETE /api/recurringexpenses/{id}
    // Deleting a rule does not delete expenses that were already generated from it.
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRecurringExpense(int id)
    {
        var userId = GetUserId();

        var rule = await _context.RecurringExpenses
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (rule is null)
        {
            return NotFound();
        }

        _context.RecurringExpenses.Remove(rule);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}