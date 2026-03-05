using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using TicketSales.Api.Consumers;
using TicketSales.Api.Data;
using TicketSales.Api.Endpoints;
using TicketSales.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(op => 
	op.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"),
	npgsql => npgsql.EnableRetryOnFailure(3)
	)
);

builder.Services.AddSingleton<IConnectionMultiplexer>(
	ConnectionMultiplexer.Connect(
		builder.Configuration.GetConnectionString("Redis")!
	)
);

builder.Services.AddSingleton<CacheService>();

builder.Services.AddSingleton<KafkaProducerService>();

builder.Services.AddHostedService<TicketConsumer>();

builder.WebHost.ConfigureKestrel(op =>
{
	op.Limits.MaxRequestBodySize = 10_240; // 10KB máximo por request
});


var app = builder.Build();

app.MapEventEndpoints();
app.MapTicketEndpoints();

using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
	var cache = scope.ServiceProvider.GetRequiredService<CacheService>();

	var events = await db.Events
		.AsNoTracking()
		.Select(e => new { e.Id, e.AvailableTickets })
		.ToListAsync();

	foreach (var e in events)
	{
		var key = $"events:{e.Id}:available";
		// Só seta se ainda não existir — evita sobrescrever em restart
		var exists = await cache.GetAsync<int?>(key);
		if (exists is null)
			await cache.SetAsync(key, e.AvailableTickets);
	}
}

app.Run();