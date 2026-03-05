using StackExchange.Redis;
using System.Text.Json;

namespace TicketSales.Api.Services;

public class CacheService
{
	private readonly IDatabase _db;

	private static readonly JsonSerializerOptions _jsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public CacheService(IConnectionMultiplexer redis)
	{
		_db = redis.GetDatabase();
	}

	public async Task<T?> GetAsync<T>(string key)
	{
		var value = await _db.StringGetAsync(key);
		if (value.IsNullOrEmpty)
			return default; //Cache miss retorna null
		return JsonSerializer.Deserialize<T>((string)value!, _jsonOptions);
	}

	public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
	{
		var json = JsonSerializer.Serialize(value, _jsonOptions);

		if (expiry.HasValue)
			await _db.StringSetAsync(key, json, expiry.Value);
		else
			await _db.StringSetAsync(key, json);
	}

	public async Task RemoveAsync(string key)
		=> await _db.KeyDeleteAsync(key);

	public async Task<long> DecrementAvailableAsync(Guid eventId)
	{
		var key = $"events:{eventId}:available";

		var script = @"
			local current = tonumber(redis.call('GET', KEYS[1]))
			if current == nil or current <= 0 then
				return 0
			end
			return redis.call('DECRBY', KEYS[1], 1)
		";

		var result = await _db.ScriptEvaluateAsync(
			script,
			new RedisKey[] { key });

		return (long)result;
	}

	// ── Lock distribuído ─────────────────────────────────
	public async Task<bool> AcquireLockAsync(string resource, string token, TimeSpan expiry)
	{
		//SET key token NX EX seconds
		//NX = Só grava se não existir (atômico)
		return await _db.StringSetAsync(
			$"lock:{resource}",
			token,
			expiry,
			When.NotExists
			);
	}

	public async Task ReleaseLockAsync(string resource, string token)
	{
		var script = @"
			if redis.call('GET', KEYS[1]) == ARGV[1] then
				return redis.call('DEL', KEYS[1])
			else
				return 0
			end
		";
		await _db.ScriptEvaluateAsync(
			script,
			new RedisKey[] { $"lock:{resource}" },
			new RedisValue[] { token });
	}
}
