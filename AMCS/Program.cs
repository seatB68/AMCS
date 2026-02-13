using AMCS.Infrastructure;
using AMCS.Infrastructure.Data;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<AMCS.Infrastructure.Data.OutboxProcessor>();

builder.Services.AddControllers();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddCors();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "AMCS Marketplace API", Version = "v1" });
});

var app = builder.Build();

var reseed = args.Contains("--reseed");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MarketplaceDbContext>();
    if (reseed)
    {
        await db.Database.EnsureDeletedAsync();
        Console.WriteLine("Database deleted.");
    }
    await db.Database.MigrateAsync();
    await DataSeeder.SeedAsync(db);
    if (reseed)
    {
        Console.WriteLine("Seeding completed. Exiting.");
        return;
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(policy => policy
    .AllowAnyOrigin()
    .AllowAnyMethod()
    .AllowAnyHeader());

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
