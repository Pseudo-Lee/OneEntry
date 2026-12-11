using Receiver.Api.Services;
using Amazon;
using Amazon.Lambda.AspNetCoreServer;
using Amazon.Lambda.AspNetCoreServer.Hosting;
using Amazon.SQS;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);


// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSingleton<ISignatureVerifier, HmacSignatureVerifier>();
builder.Services.AddSingleton<IEventStore, EventStore>();
builder.Services.AddSingleton<IAmazonSQS>(services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var regionName = configuration["AWS_REGION"] ?? "us-east-1";
    return new AmazonSQSClient(RegionEndpoint.GetBySystemName(regionName));
});
builder.Services.AddSingleton<IQueuePublisher, SqsQueuePublisher>();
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
