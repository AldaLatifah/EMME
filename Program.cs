using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Http.Features;
using Velex.Data;
using Velex.Helpers;
using Microsoft.AspNetCore.SignalR;
using Velex.Hubs;
using Velex.Services.Interfaces;
using Velex.Services;
using Velex.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<FormOptions>(options =>
{
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartBodyLengthLimit = 50 * 1024 * 1024;
});

System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

// Add services to the container.
builder.Services.AddRazorPages();
var db = builder.Configuration.GetSection("Database");
var opts = db.GetSection("Options");
var host = db["Host"];
//var port = db.GetValue<int>("Port");
var name = db["Name"];
var user = db["Username"];
var pwd = db["Password"];
var encrypt = opts.GetValue<bool>("Encrypt");
var trust = opts.GetValue<bool>("TrustServerCertificate");
var timeout = opts.GetValue<int>("ConnectTimeout");
var mars = opts.GetValue<bool>("MultipleActiveResultSets");
var pooling = opts.GetValue<bool>("Pooling");
var maxPool = opts.GetValue<int>("MaxPoolSize");
var minPool = opts.GetValue<int>("MinPoolSize");
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
var connectionString = string.IsNullOrWhiteSpace(defaultConnection)
    ? $"Server={host};Database={name};User ID={user};Password={pwd};Encrypt={encrypt};TrustServerCertificate={trust};Connect Timeout={timeout};MultipleActiveResultSets={mars};Pooling={pooling};Max Pool Size={maxPool};Min Pool Size={minPool};"
    : defaultConnection;

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddHostedService<EmailNotificationWorker>();
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

await AdminUserSeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();
app.UseSession();

app.MapHub<NotificationHub>("/notificationHub");

// var hubContext = app.Services.GetRequiredService<IHubContext<NotificationHub>>();
// SignalRHelper.Init(hubContext);

app.UseStaticFiles();
app.MapGet("/db-test", async () =>
{
    try
    {
        using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        var version = conn.ServerVersion;
        await conn.CloseAsync();
        return Results.Ok(new { ok = true, serverVersion = version });
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});
app.MapRazorPages();

app.MapPost("/api/notifications/read/{id}", async (long id, AppDbContext db, HttpContext context) =>
{
    var user = SessionHelper.GetUserSession(context);
    if (user == null) return Results.Unauthorized();

    var notification = await db.EquipmentMappingActivityNotifications.FindAsync(id);
    if (notification == null) return Results.NotFound();

    if (notification.RecipientRole != user.Role)
    {
        return Results.Forbid();
    }

    notification.IsRead = true;
    notification.UpdatedBy = user.Id;
    notification.UpdatedAt = DateTime.Now;

    await db.SaveChangesAsync();
    return Results.Ok(new { success = true });
});

app.Run();
