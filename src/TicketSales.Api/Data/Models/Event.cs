namespace TicketSales.Api.Data.Models;

public class Event
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public int TotalTickets { get; set; }
    public int AvailableTickets { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedAt { get; set; }
}