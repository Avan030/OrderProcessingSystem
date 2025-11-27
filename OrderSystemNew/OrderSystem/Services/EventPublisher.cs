using Azure;
using Azure.Messaging.EventGrid;
using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;
using System.Text.Json;
using OrderSystem.Models;

namespace OrderSystem.Services;

public class EventPublisher : IEventPublisher
{
    private readonly IConfiguration _config;
    private readonly EventGridPublisherClient? _egClient;
    private readonly EventHubProducerClient? _ehClient;

    public EventPublisher(IConfiguration config)
    {
        _config = config;
        var egEndpoint = _config["EventGrid:TopicEndpoint"];
        var egKey = _config["EventGrid:TopicKey"];

        if (!string.IsNullOrEmpty(egEndpoint) && !string.IsNullOrEmpty(egKey))
        {
            _egClient = new EventGridPublisherClient(new Uri(egEndpoint), new AzureKeyCredential(egKey));
        }

        var ehConnection = _config["EventHub:ConnectionString"];
        var ehName = _config["EventHub:EventHubName"];
        if (!string.IsNullOrEmpty(ehConnection) && !string.IsNullOrEmpty(ehName))
        {
            _ehClient = new EventHubProducerClient(ehConnection, ehName);
        }
    }

    public async Task PublishOrderCreatedAsync(Order order)
    {
        var data = new { order.Id, order.CustomerName, order.Product, order.Quantity, order.Status, order.CreatedAt };

        if (_egClient != null)
        {
            var evt = new EventGridEvent($"orders/{order.Id}", "Order.Created", "1.0", data);
            await _egClient.SendEventAsync(evt);
            return;
        }

        if (_ehClient != null)
        {
            using EventDataBatch batch = await _ehClient.CreateBatchAsync();
            var json = JsonSerializer.Serialize(data);
            batch.TryAdd(new EventData(json));
            await _ehClient.SendAsync(batch);
            return;
        }

    }
}
