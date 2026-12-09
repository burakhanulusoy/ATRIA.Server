using ATRIA.Infrastructure.Extensions;
using ATRIA.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.


// Persistence servisleri (DbContext + interceptor). Program.cs'i API adımında baştan düzenleyeceğiz.
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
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
