using S7.DataLink.Core;
using S7.DataLink.Test.PollingJobs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddS7DataLink();

builder.Services.AddTransient<DefaultJob>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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