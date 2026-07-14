using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using S7.DataLink.Core;
using S7.DataLink.Test.Models;
using S7.DataLink.Test.PollingJobs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddS7DataLink();

builder.Services.AddTransient<DefaultJob>();
builder.Services.AddTransient<ReadValueJob>();
builder.Services.AddTransient<LongWaitJob>();
builder.Services.AddTransient<SocketExceptionOnceJob>();
builder.Services.AddSingleton<PlcTestRunRegistry>();

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var assembly = Assembly.GetExecutingAssembly();
    var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}.xml");
    if (File.Exists(xmlPath)) options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

var app = builder.Build();

app.UseS7DataLink();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Redirect("/swagger"));

app.UseAuthorization();

app.MapControllers();

app.Run();
