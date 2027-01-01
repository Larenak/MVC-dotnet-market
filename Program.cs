using System.Globalization;
using System.Security.Claims;
using Market.Data;
using Market.Models;
using Market.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Укажите ConnectionStrings:DefaultConnection в appsettings.json.");
builder.Services.AddDbContext<MarketDbContext>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
builder.Services.AddScoped<CurrentAccount>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<CartSummary>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.Name = "Lavka.Session";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.Events.OnValidatePrincipal = async context =>
    {
        var current = context.HttpContext.RequestServices.GetRequiredService<CurrentAccount>();
        var user = context.Principal!;
        var account = await current.FindAsync(user);
        if (account is null || user.FindFirstValue("stamp") != account.Stamp.ToString())
        {
            context.RejectPrincipal();
        }
    };
});
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<WriteTransaction>();
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, field) => $"Проверьте поле «{field}».");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Заполните поле.");
});

var culture = new CultureInfo("ru-RU");
culture.NumberFormat.NumberDecimalSeparator = ".";
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;
var app = builder.Build();
if (args.Contains("--demo"))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    await DemoCatalog.SeedAsync(services.GetRequiredService<MarketDbContext>(), services.GetRequiredService<IPasswordHasher<Account>>());
    return;
}

app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
