using Confluent.Kafka;
using System.Text.Json;
using TicketSales.Api.Endpoints;

namespace TicketSales.Api.Services;

public class KafkaProducerService : IDisposable
{
	private readonly IProducer<string, string> _producer;
	private readonly ILogger<KafkaProducerService> _logger;
	private static readonly JsonSerializerOptions _jsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public KafkaProducerService(
		IConfiguration config, 
		ILogger<KafkaProducerService> logger)
	{
		_logger = logger;

		var producerConfig = new ProducerConfig
		{
			BootstrapServers = config["Kafka:BootstrapServers"],
			// Garante que a mensagem foi gravada no broker antes de confirmar
			Acks = Acks.Leader,
			
			// Retry automático em falhas transitórias de rede
			MessageSendMaxRetries = 3,
			RetryBackoffMs = 1000,

			// Agrupa mensagens em batch para reduzir I/O
			// Espera até 5ms para acumular mensagens antes de enviar
			LingerMs = 5,

			// Comprime as mensagens — reduz banda e memória
			CompressionType = CompressionType.Snappy
		};

		_producer = new ProducerBuilder<string, string>(producerConfig).Build();
	}

	public async Task PublishAsync<T>(string topic, T message)
	{
		var json = JsonSerializer.Serialize(message, _jsonOptions);

		var kafkaMessage = new Message<string, string>
		{
			// Key = EventId garante que reservas do mesmo evento
			// vão para a mesma partição — mantém ordem por evento
			Key = ExtractEventId(message),
			Value = json
		};
	}

	// Extrai o EventId para usar como key da partição
	private static string ExtractEventId<T>(T message)
	{
		if (message is null) return Guid.NewGuid().ToString();

		var json = JsonSerializer.Serialize(message, _jsonOptions);
		var doc = JsonDocument.Parse(json);

		return doc.RootElement.TryGetProperty("eventId", out var id)
			? id.GetString() ?? Guid.NewGuid().ToString()
			: Guid.NewGuid().ToString();
	}

	public void Dispose() => _producer?.Dispose();
}
