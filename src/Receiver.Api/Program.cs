using Receiver.Api.Services;
using Amazon;
using Amazon.Lambda.AspNetCoreServer;
using Amazon.Lambda.AspNetCoreServer.Hosting;
using Amazon.SQS;

var builder = WebApplication.CreateBuilder(args);

// Adapts ASP.NET Core's HTTP pipeline to API Gateway's HTTP API payload format.
builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);

// Register the webhook endpoint and its application services.
builder.Services.AddControllers();
builder.Services.AddSingleton<ISignatureVerifier, HmacSignatureVerifier>();
builder.Services.AddSingleton<IEventStore, EventStore>();

// The AWS SDK uses the Lambda execution role in AWS and the local AWS
// credential chain during development.
builder.Services.AddSingleton<IAmazonSQS>(services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var regionName = configuration["AWS_REGION"] ?? "us-east-1";
    return new AmazonSQSClient(RegionEndpoint.GetBySystemName(regionName));
});

// The receiver publishes durable messages to SQS rather than using an
// in-memory channel, which would be lost when a Lambda environment stops.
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
