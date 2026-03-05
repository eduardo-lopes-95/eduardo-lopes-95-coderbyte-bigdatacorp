using Microsoft.EntityFrameworkCore;
using TicketSales.Api.Data.Models;

namespace TicketSales.Api.Data;

public class AppDbContext : DbContext
{
	public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
	{
	}

	public DbSet<Event> Events => Set<Event>();
	public DbSet<Ticket> Tickets => Set<Ticket>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Event>(e =>
		{
			e.ToTable("events");
			e.Property(x => x.Id).HasColumnName("id");
			e.Property(x => x.Name).HasColumnName("name");
			e.Property(x => x.Venue).HasColumnName("venue");
			e.Property(x => x.EventDate).HasColumnName("event_date");
			e.Property(x => x.TotalTickets).HasColumnName("total_tickets");
			e.Property(x => x.AvailableTickets).HasColumnName("available_tickets");
			e.Property(x => x.Price).HasColumnName("price");
			e.Property(x => x.CreatedAt).HasColumnName("created_at");
		});

		modelBuilder.Entity<Ticket>(e =>
		{
			e.ToTable("tickets");
			e.Property(x => x.Id).HasColumnName("id");
			e.Property(x => x.EventId).HasColumnName("event_id");
			e.Property(x => x.UserEmail).HasColumnName("user_email");
			e.Property(x => x.Status).HasColumnName("status");
			e.Property(x => x.ReservedAt).HasColumnName("reserved_at");
			e.Property(x => x.ConfirmedAt).HasColumnName("confirmed_at");
		});
	}
}