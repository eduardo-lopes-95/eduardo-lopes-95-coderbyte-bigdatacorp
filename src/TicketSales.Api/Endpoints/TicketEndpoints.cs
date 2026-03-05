using System.Net.NetworkInformation;
using TicketSales.Api.Services;

namespace TicketSales.Api.Endpoints;

public static class TicketEndpoints
{
	public static void MapTicketEndpoints(this WebApplication app)
	{
		app.MapPost("/tickets/reserve", async (
			ReserveTicketRequest request,
			HttpContext context,
			KafkaProducerService kafka,
			CacheService cache,
			ILogger<Program> logger) =>
		{
			var clientIp = context.Request.Headers["X-Real-IP"]
			.FirstOrDefault()
			?? context.Connection.RemoteIpAddress?.ToString()
			?? "unknown";

			// Você pode logar ou usar para rastreio adicional
			logger.LogInformation("Reserva de {Email} via IP {IP}", request.UserEmail, clientIp);

			var lockToken = Guid.NewGuid().ToString();
			var lockResource = $"event:{request.EventId}";

			var acquired = await cache.AcquireLockAsync(
				lockResource, lockToken, TimeSpan.FromSeconds(5)
			);

			if (!acquired)
				return Results.StatusCode(429); //Too Many Requests

			try
			{
				var remaining = await cache.DecrementAvailableAsync(request.EventId);

				if(remaining == 0)
				{
					await cache.SetAsync(
						$"events:{request.EventId}:available", 0
					);
					return Results.Conflict("Ingressos esgogatos");
				}

				await kafka.PublishAsync("ticket-reservations", request);

				return Results.Accepted("/tickets/reserve", new
				{
					Message = "Reserva recebida",
					RemainingTickets = remaining
				});
			}
			finally
			{
				await cache.ReleaseLockAsync(lockResource, lockToken);
			}
		});
	}
}

public record ReserveTicketRequest (
	Guid EventId,
	string UserEmail);
