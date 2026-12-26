using EvenSteven.Api.Features.Rooms.CreateRoom;
using EvenSteven.Infrastructure.Storage.ConnectionFactory;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Migrations;
using EvenSteven.Infrastructure.Storage.Repositories;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Infrastructure.Storage.TypeHandlers;

using FluentMigrator.Runner;

namespace EvenSteven.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var connectionString = FormSqliteConnectionString(builder);

        // Register type handlers for correct db work
        builder.Services.RegisterSqliteTypeHandlers();

        builder.Services.AddSingleton<IDbConnectionFactory>(_ => new SqliteConnectionFactory(connectionString));

        builder.Services.AddScoped<IDbSession, DbSession>();
        builder.Services.AddScoped<IRoomRepository, SqliteRoomRepository>();
        builder.Services.AddScoped<IParticipantRepository, SqliteParticipantRepository>();
        builder.Services.AddScoped<IParticipantDeviceRepository, SqliteParticipantDeviceRepository>();
        builder.Services.AddScoped<IExpenseRepository, SqliteExpenseRepository>();

        builder.Services.AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSQLite()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(MigrationAssemblyMarker).Assembly).For.All())
            .AddLogging(lb => lb.AddFluentMigratorConsole());

        builder.Services.AddProblemDetails();
        builder.Services.AddScoped<CreateRoomHandler>();
        // TODO: Change origins to env
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
                policy.WithOrigins("https://localhost:7053")
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials());
        });

        builder.Services.AddControllers();
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();

        var app = builder.Build();

        // TODO: Check in FluentMigrator docs
        using (var scope = app.Services.CreateScope())
        {
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.MigrateUp();
        }

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();
        app.UseCors();

        app.UseAuthorization();


        app.MapPost("/api/rooms", (
            CreateRoomRequest request,
            HttpContext httpContext,
            CreateRoomHandler handler,
            CancellationToken cancellationToken) =>
            handler.HandleAsync(request, httpContext, cancellationToken));

        app.Run();
    }

    private static string FormSqliteConnectionString(WebApplicationBuilder builder)
    {
        string? dbPath = builder.Configuration["DB_PATH"];

        return string.IsNullOrWhiteSpace(dbPath)
            ? throw new InvalidOperationException("DB_PATH is not configured")
            : $"Data Source={dbPath};Foreign Keys=True";
    }
}
