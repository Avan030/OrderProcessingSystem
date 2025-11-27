using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrderSystem.Models;
using System.Text.Json;

public class IndexModel : PageModel
{
    private readonly IHttpClientFactory _httpFactory;
    public IndexModel(IHttpClientFactory httpFactory)
    {
        _httpFactory = httpFactory;
    }

    [BindProperty]
    public Order NewOrder { get; set; } = new();

    public List<Order>? Orders { get; set; }

    public string? FeedbackMessage { get; set; }

    public async Task OnGetAsync()
    {
        await LoadOrdersAsync();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        var client = _httpFactory.CreateClient();
        try
        {
            var resp = await client.PostAsJsonAsync("/api/orders", NewOrder);
            if (resp.IsSuccessStatusCode)
            {
                FeedbackMessage = "Order submitted successfully.";
                NewOrder = new Order();
            }
            else
            {
                FeedbackMessage = $"Failed: {resp.StatusCode}";
            }
        }
        catch (Exception ex)
        {
            FeedbackMessage = ex.Message;
        }
        await LoadOrdersAsync();
        return Page();
    }

    private async Task LoadOrdersAsync()
    {
        var client = _httpFactory.CreateClient();
        try
        {
            var resp = await client.GetAsync("/api/orders");
            if (!resp.IsSuccessStatusCode) { Orders = new List<Order>(); return; }
            using var stream = await resp.Content.ReadAsStreamAsync();
            Orders = await JsonSerializer.DeserializeAsync<List<Order>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<Order>();
        }
        catch
        {
            Orders = new List<Order>();
        }
    }
}
