using Receiver.Api.Services;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSingleton<ISignatureVerifier, HmacSignatureVerifier>();
builder.Services.AddSingleton<IEventStore, EventStore>();
builder.Services.AddSingleton<InMemoryQueue>();
builder.Services.AddSingleton<IQueuePublisher>(services => services.GetRequiredService<InMemoryQueue>());
builder.Services.AddSingleton<IQueueConsumer>(services => services.GetRequiredService<InMemoryQueue>());
builder.Services.AddScoped<ISalesWebhookService, SalesWebhookService>();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
