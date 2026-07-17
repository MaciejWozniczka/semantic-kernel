using Customer.API.Services;
using Microsoft.OpenApi.Models;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// Rejestruje usługi aplikacji w kontenerze DI.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Customer API",
        Version = "v1",
        Description = "A simple API to manage customer data"
    });

    // Wskazuje plik XML z komentarzami używany przez Swaggera.
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
});

// Rejestruje repozytorium klientów jako singleton, bo działa jak pamięciowa baza danych.
builder.Services.AddSingleton<CustomerRepository>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Konfiguruje potok obsługi żądań HTTP.
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Customer API V1");
    c.RoutePrefix = string.Empty; // Udostępnia Swagger UI pod adresem głównym aplikacji.
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
