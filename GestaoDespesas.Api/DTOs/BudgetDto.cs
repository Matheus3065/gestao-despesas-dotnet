namespace GestaoDespesas.Api.DTOs;

// Data returned to the client when reading a monthly budget
public class BudgetDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Amount { get; set; }
}