using Azure.Messaging.EventHubs.Consumer;
using Azure.Messaging.EventHubs;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderSystem.Services;
using System.Text.Json;
using OrderSystem.Models;

namespace OrderSystem.Background;

public class EventHubWorker : BackgroundService
{
    private readonly ILogger<EventHubWorker> _logger;
    private readonly IConfiguration _config;
    private readonly IOrderRepository _repo;
    private EventHubConsumerClient? _consumer;

    public EventHubWorker(ILogger<EventHubWorker> logger, IConfiguration config, IOrderRepository repo)
    {
        _logger = logger;
        _config = config;
        _repo = repo;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var connection = _config["EventHub:ConnectionString"];
        var hubName = _config["EventHub:EventHubName"];
        var group = _config["EventHub:ConsumerGroup"] ?? EventHubConsumerClient.DefaultConsumerGroupName;
        if (!string.IsNullOrEmpty(connection) && !string.IsNullOrEmpty(hubName))
        {
            _consumer = new EventHubConsumerClient(group, connection, hubName);
            _logger.LogInformation("EventHub consumer initialized for {hub}", hubName);
        }
        else
        {
            _logger.LogWarning("EventHub connection not configured; worker will be idle.");
        }
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_consumer == null) return;

        await foreach (PartitionEvent pe in _consumer.ReadEventsAsync(stoppingToken))
        {
            try
            {
                var body = pe.Data.EventBody.ToString();
                _logger.LogInformation("Event received: {body}", body);
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("id", out var idProp))
                {
                    var id = idProp.GetString();
                    if (!string.IsNullOrEmpty(id))
                    {
                        var order = await _repo.GetAsync(id);
                        if (order != null)
                        {
                            order.Status = "Processed";
                            await _repo.UpdateAsync(order);
                            _logger.LogInformation("Order {id} processed", id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing event");
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_consumer != null) await _consumer.CloseAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
