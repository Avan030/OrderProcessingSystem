using Microsoft.Azure.Cosmos;
using OrderSystem.Models;

namespace OrderSystem.Services;

public class CosmosOrderRepository : IOrderRepository
{
    private readonly Container _container;

    public CosmosOrderRepository(CosmosClient client, IConfiguration config)
    {
        var db = client.GetDatabase(config["Cosmos:DatabaseId"]);
        _container = db.GetContainer(config["Cosmos:ContainerId"]);
    }

    public async Task<Order> CreateAsync(Order order)
    {
        var response = await _container.CreateItemAsync(order, new PartitionKey(order.Id));
        return response.Resource;
    }

    public async Task<Order?> GetAsync(string id)
    {
        try
        {
            var resp = await _container.ReadItemAsync<Order>(id, new PartitionKey(id));
            return resp.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IEnumerable<Order>> GetAllAsync()
    {
        var q = _container.GetItemQueryIterator<Order>("SELECT * FROM c");
        var list = new List<Order>();
        while (q.HasMoreResults)
        {
            var res = await q.ReadNextAsync();
            list.AddRange(res.Resource);
        }
        return list;
    }

    public async Task UpdateAsync(Order order)
    {
        await _container.UpsertItemAsync(order, new PartitionKey(order.Id));
    }
}
