
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TicketSales.Api.Data;
using TicketSales.Api.Data.Models;
using TicketSales.Api.Endpoints;
using TicketSales.Api.Services;

namespace TicketSales.Api.Consumers;

public class TicketConsumer : BackgroundService
{
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly IConfiguration _config;
	private readonly ILogger<TicketConsumer> _logger;
	private static readonly JsonSerializerOptions _jsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public TicketConsumer(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<TicketConsumer> logger)
	{
		_scopeFactory = scopeFactory;
		_config = config;
		_logger = logger;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		await Task.Run(() => Consume(stoppingToken), stoppingToken);
	}

	private void Consume(CancellationToken stoppingToken)
	{
		var consumerConfig = new ConsumerConfig
		{
			BootstrapServers = _config["Kafka:BootstrapServers"],
			GroupId = "ticket-consumer-group",
			AutoOffsetReset = AutoOffsetReset.Earliest,
			EnableAutoCommit = false,
		};

		using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
		consumer.Subscribe("ticket-reservations");

		_logger.LogInformation("TicketConsumer iniciado e aguardando mensagens...");

		while(!stoppingToken.IsCancellationRequested)
		{
			try
			{
				var result = consumer.Consume(TimeSpan.FromSeconds(1));
				if (result is null) continue;
				_logger.LogInformation($"Mensagem recebida: {result.Offset}");
				
				using var scope = _scopeFactory.CreateScope();
				var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
				var cache = scope.ServiceProvider.GetRequiredService<CacheService>();
				
				var request = JsonSerializer.Deserialize<ReserveTicketRequest>(result.Message.Value, _jsonOptions);

				if(request is null)
				{
					_logger.LogWarning("Mensagem inválida: {Message}", result.Message.Value);
					consumer.Commit(result);
					continue;
				}

				ProcessReservation(db, cache, request).GetAwaiter().GetResult();

				consumer.Commit(result);
			}
			catch (ConsumeException ex)
			{
				_logger.LogError(ex, "Erro ao consumir mensagem");
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Erro ao processar reserva");
				// Não commita — mensagem será reprocessada
			}
		}
	}

	private async Task ProcessReservation(
		AppDbContext db,
		CacheService cache,
		ReserveTicketRequest request)
	{
		var ev = await db.Events
			.Where(e => e.Id == request.EventId)
			.FirstOrDefaultAsync();

		if(ev is null)
		{
			_logger.LogWarning("Evento não encontrado: {EventId}", request.EventId);
			return;
		}

		if(ev.AvailableTickets <= 0)
		{
			_logger.LogInformation("Sem tickets disponíveis para o evento: {EventId}", request.EventId);
			return;
		}

		await using var transaction = await db.Database.BeginTransactionAsync();

		try
		{
			var ticket = new Ticket
			{
				Id = Guid.NewGuid(),
				EventId = request.EventId,
				UserEmail = request.UserEmail,
				Status = TicketStatus.Confirmed,
				ReservedAt = DateTime.UtcNow,
				ConfirmedAt = DateTime.UtcNow
			};

			db.Tickets.Add(ticket);

			await db.Events
				.Where(e => e.Id == request.EventId && e.AvailableTickets > 0)
				.ExecuteUpdateAsync(e => e.SetProperty(ev => ev.AvailableTickets, ev => ev.AvailableTickets - 1));

			await db.SaveChangesAsync();
			await transaction.CommitAsync();

			await cache.RemoveAsync($"events:{request.EventId}");
			await cache.RemoveAsync($"events:all");

			_logger.LogInformation($"Ticket confirmado {ticket.Id} para {ticket.UserEmail}");
		}
		catch
		{
			await transaction.RollbackAsync();
			throw; // relança para o Consumer não commitar o offset
		}
	}
}
