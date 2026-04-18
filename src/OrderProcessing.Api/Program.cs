using OrderProcessing.Api.Services.Contracts;
using OrderProcessing.Api.Services.Implementations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<IOrderProcessor, OrderProcessor>();
builder.Services.AddSingleton<IStatisticsCollector, StatisticsCollector>();
builder.Services.AddSingleton<IRandomGenerator, RandomGenerator>();

var useWrongRequestContextLifetime = builder.Configuration.GetValue<bool>("BugDemo:UseWrongRequestContextLifetime");
if (useWrongRequestContextLifetime)
{
    builder.Services.AddSingleton<IRequestContext, RequestContext>();
}
else
{
    builder.Services.AddScoped<IRequestContext, RequestContext>();
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();

