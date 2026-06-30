namespace Elsa.MassTransit.Events;

public class ReviewAddedEvent
{
    public int ProductId { get; set; }
    public int Rating { get; set; }
}