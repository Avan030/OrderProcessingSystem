using Microsoft.Azure.Cosmos;
using OrderSystem.Models;
using OrderSystem.Services;
using OrderSystem.Background;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddHttpClient();

var useCosmos = builder.Configuration.GetValue<bool>("UseCosmos");


    var account = builder.Configuration["Cosmos:Account"];
    var key = builder.Configuration["Cosmos:Key"];
    var client = new CosmosClient(account, key, new CosmosClientOptions
    {
        ApplicationName = "OrderSystem",
        MaxRetryAttemptsOnRateLimitedRequests = 9,
        MaxRetryWaitTimeOnRateLimitedRequests = TimeSpan.FromSeconds(30)
    });
    builder.Services.AddSingleton(client);
    builder.Services.AddScoped<IOrderRepository, CosmosOrderRepository>();

//else
//{
//    builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
//}

builder.Services.AddSingleton<IEventPublisher, EventPublisher>();

// Hosted worker to consume Event Hub
builder.Services.AddHostedService<EventHubWorker>();

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    
}

app.UseStaticFiles();
app.UseRouting();

app.MapRazorPages();
app.MapControllers();

app.Run();
