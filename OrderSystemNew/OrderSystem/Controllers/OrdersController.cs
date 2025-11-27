using Microsoft.AspNetCore.Mvc;
using OrderSystem.Models;
using OrderSystem.Services;

namespace OrderSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderRepository _repo;
    private readonly IEventPublisher _publisher;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IOrderRepository repo, IEventPublisher publisher, ILogger<OrdersController> logger)
    {
        _repo = repo;
        _publisher = publisher;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Order order)
    {
        if (order == null) return BadRequest();
        var created = await _repo.CreateAsync(order);
        await _publisher.PublishOrderCreatedAsync(created);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var o = await _repo.GetAsync(id);
        if (o == null) return NotFound();
        return Ok(o);
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var list = await _repo.GetAllAsync();
        return Ok(list);
    }
}
