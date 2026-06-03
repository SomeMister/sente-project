using Microsoft.EntityFrameworkCore;
using Sente.Api.Data;
using Sente.Api.Endpoints;
using Sente.Modules.Finance;
using Sente.Modules.Finance.Application;
using Sente.Modules.Finance.Domain;
using Sente.Modules.Warehouse;
using Sente.Modules.Warehouse.Application;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Default")
        ?? "Data Source=sente.db"));

builder.Services.AddScoped<IWarehouseDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<IFinanceDbContext>(sp => sp.GetRequiredService<AppDbContext>());

builder.Services.AddWarehouseModule();
builder.Services.AddFinanceModule();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!db.AppSettings.Any())
        db.AppSettings.Add(AppSettings.Create(10000m));
    db.SaveChanges();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.MapWarehouseEndpoints();
app.MapFinanceEndpoints();

app.Run();
