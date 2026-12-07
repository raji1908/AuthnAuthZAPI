using System.ComponentModel.DataAnnotations;

namespace PracticeApi.Models;

public record Order(int Id, string CustomerEmail, decimal Total)
{
    public Order() : this(0, string.Empty, 0m)
    {
    }

    [Required]
    [EmailAddress]
    public string CustomerEmail { get; init; } = CustomerEmail;
    
}