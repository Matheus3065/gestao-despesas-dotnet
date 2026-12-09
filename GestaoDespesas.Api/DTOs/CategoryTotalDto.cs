namespace GestaoDespesas.Api.DTOs;  

//Total spent in a single category during the select mounth
public class CategoryTotalDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal Total { get; set; }

    //share of month's total expenses, from 0 to 100
    public decimal Percentage { get; set; }
}