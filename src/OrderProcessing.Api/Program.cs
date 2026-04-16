using OrderProcessing.Api.Services.Contracts;
using OrderProcessing.Api.Services.Implementations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<IOrderProcessor, OrderProcessor>();
builder.Services.AddScoped<IRequestContext, RequestContext>();
builder.Services.AddSingleton<IStatisticsCollector, StatisticsCollector>();
builder.Services.AddSingleton<IRandomGenerator, RandomGenerator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();

