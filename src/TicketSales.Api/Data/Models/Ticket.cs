namespace TicketSales.Api.Data.Models;

public enum TicketStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2
}

public class Ticket
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;
    public string UserEmail { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Pending;
    public DateTime ReservedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
}