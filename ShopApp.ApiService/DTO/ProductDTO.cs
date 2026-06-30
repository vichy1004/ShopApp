using System.ComponentModel.DataAnnotations;

public class ProductDTO
{
    [Required]
    [MaxLength(100)]
    public string? Name { get; set; }
}