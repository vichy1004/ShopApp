using System.ComponentModel.DataAnnotations;

public class ReviewDTO
{
    [Required]
    public int ProductId { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Text { get; set; } = "";

    [Range(1, 5)]
    public int Rating { get; set; }
}