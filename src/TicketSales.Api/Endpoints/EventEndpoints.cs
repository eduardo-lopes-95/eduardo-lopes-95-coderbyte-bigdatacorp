using Microsoft.EntityFrameworkCore;
using System.Runtime.CompilerServices;
using TicketSales.Api.Data;
using TicketSales.Api.Services;

namespace TicketSales.Api.Endpoints;

public static class EventEndpoints
{
	public static void MapEventEndpoints(this WebApplication app)
	{
		app.MapGet("/events", async (
			AppDbContext db,
			CacheService cache) =>
		{
			//Busca no cache primeiro
			var cached = await cache.GetAsync<List<EventResponse>>("events:all");
			if (cached is not null)
				return Results.Ok(cached);

			//Cache miss - busca no banco
			var events = await db.Events
			.AsNoTracking() //não rastreia mudanças - ideal para leitura
			.Select(e => new EventResponse(
				e.Id,
				e.Name,
				e.Venue,
				e.EventDate,
				e.AvailableTickets,
				e.Price
			)).ToListAsync();

			//Salva no cache por 60 segundos
			await cache.SetAsync("events:all", events, TimeSpan.FromSeconds(60));

			return Results.Ok(events);
		});

		app.MapGet("/events/{id:guid}", async(
			Guid id,
			AppDbContext db,
			CacheService cache) =>
			{
				var cacheKey = $"events:{id}";
				var cached = await cache.GetAsync<EventResponse>(cacheKey);
				if (cached is not null)
					return Results.Ok(cached);

				var e = await db.Events
				.AsNoTracking()
				.Where(x => x.Id == id)
				.Select(x => new EventResponse(
					x.Id,
					x.Name,
					x.Venue,
					x.EventDate,
					x.AvailableTickets,
					x.Price
				)).FirstOrDefaultAsync();

				if (e is null) return Results.NotFound();

				await cache.SetAsync(cacheKey, e, TimeSpan.FromSeconds(30));
				return Results.Ok(e);
			}
		);
	}
}

public record EventResponse(
	Guid Id,
	string Name,
	string Venue,
	DateTime EventDate,
	int AvailableTickets,
	decimal Price);