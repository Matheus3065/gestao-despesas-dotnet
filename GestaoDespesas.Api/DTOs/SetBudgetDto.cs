using System.ComponentModel.DataAnnotations;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client to set a month's budget.
// Year and month come from the URL, so only the amount is needed here.
public class SetBudgetDto
{
    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }
}