namespace GestaoDespesas.Api.Models;

// How often a recurring expense repeats.
// Using an enum restricts the value to a fixed set of valid options.
public enum RecurrenceFrequency
{
    Weekly = 1,
    Monthly = 2,
    Yearly = 3
}