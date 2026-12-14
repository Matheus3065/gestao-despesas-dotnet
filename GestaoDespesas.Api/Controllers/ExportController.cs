using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestaoDespesas.Api.Data;

namespace GestaoDespesas.Api.Controllers;

// Exports the authenticated user's data as downloadable files.
// Route: /api/export
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExportController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ExportController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId()
    {
        return User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new UnauthorizedAccessException();
    }

    // GET /api/export/expenses
// GET /api/export/expenses?startDate=2026-09-01&endDate=2026-12-31&categoryId=2
// GET /api/export/expenses?delimiter=;   (for Excel with Portuguese regional settings)
// Returns a CSV file with the user's expenses, optionally filtered
[HttpGet("expenses")]
public async Task<IActionResult> ExportExpenses(
    [FromQuery] DateTime? startDate,
    [FromQuery] DateTime? endDate,
    [FromQuery] int? categoryId,
    [FromQuery] string delimiter = ",")
{
    // Only two delimiters are supported: comma (default) and semicolon.
    // Excel with Portuguese regional settings expects semicolons.
    if (delimiter != "," && delimiter != ";")
    {
        return BadRequest("Delimiter must be ',' or ';'.");
    }

    var userId = GetUserId();

    var query = _context.Expenses.Where(e => e.UserId == userId);

    if (startDate.HasValue)
    {
        query = query.Where(e => e.Date >= startDate.Value);
    }

    if (endDate.HasValue)
    {
        query = query.Where(e => e.Date <= endDate.Value);
    }

    if (categoryId.HasValue)
    {
        query = query.Where(e => e.CategoryId == categoryId.Value);
    }

    var rows = await query
        .OrderBy(e => e.Date)
        .Select(e => new
        {
            e.Date,
            e.Description,
            CategoryName = e.Category != null ? e.Category.Name : string.Empty,
            e.Amount
        })
        .ToListAsync();

    var csv = new StringBuilder();
    csv.AppendLine(string.Join(delimiter, "Date", "Description", "Category", "Amount"));

    foreach (var row in rows)
    {
        // InvariantCulture guarantees "2026-12-05" and "12.50" regardless of
        // the server's regional settings
        var amount = row.Amount.ToString("0.00", CultureInfo.InvariantCulture);

        // With ";" the file targets Excel with a decimal comma (12,50)
        if (delimiter == ";")
        {
            amount = amount.Replace('.', ',');
        }

        csv.AppendLine(string.Join(delimiter,
            row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            EscapeCsv(row.Description, delimiter),
            EscapeCsv(row.CategoryName, delimiter),
            amount));
    }

    // The UTF-8 BOM (byte order mark) tells Excel the file is UTF-8,
    // so accented characters (e.g. "Alimentação") display correctly
    var bytes = Encoding.UTF8.GetPreamble()
        .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
        .ToArray();

    var fileName = $"expenses-{DateTime.UtcNow:yyyyMMdd}.csv";

    return File(bytes, "text/csv", fileName);
}

// Makes a text value safe to place in a CSV cell
private static string EscapeCsv(string value, string delimiter)
{
    // Security: spreadsheets treat cells starting with = + - @ as formulas
    // ("CSV injection"). A leading apostrophe forces them to be read as text.
    if (value.Length > 0 && "=+-@".Contains(value[0]))
    {
        value = "'" + value;
    }

    // Values containing the delimiter, quotes or line breaks must be wrapped
    // in quotes, and any quote inside the value is doubled
    if (value.IndexOfAny(new[] { delimiter[0], '"', '\n', '\r' }) >= 0)
    {
        value = "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    return value;
}
}