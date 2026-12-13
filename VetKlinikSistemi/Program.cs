using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.Mcp;
using VetKlinikSistemi.Models.Entities;
using VetKlinikSistemi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<KlinikService>();
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<RandevuService>();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<VetKlinikTools>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// MCP ucu yetkilendirme katmanı
app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/mcp"), mcpApp =>
{
    mcpApp.Use(async (context, next) =>
    {
        var config = context.RequestServices.GetRequiredService<IConfiguration>();
        var beklenenKey = config["Mcp:ApiKey"];
        var authHeader = context.Request.Headers.Authorization.ToString();
        var gelenKey = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authHeader["Bearer ".Length..].Trim()
            : context.Request.Headers["X-Api-Key"].ToString();

        if (string.IsNullOrEmpty(beklenenKey) || gelenKey != beklenenKey)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Yetkisiz erişim: Geçerli MCP API anahtarı gerekli.");
            return;
        }

        var email = context.Request.Headers["X-User-Email"].FirstOrDefault()
                    ?? config["Mcp:DefaultUserEmail"];

        if (!string.IsNullOrEmpty(email))
        {
            var userManager = context.RequestServices.GetRequiredService<UserManager<AppUser>>();
            var user = await userManager.FindByEmailAsync(email);
            if (user is not null)
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, user.Id),
                    new(ClaimTypes.Email, user.Email ?? "")
                };
                context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "McpBearer"));
            }
        }

        await next();
    });
});

app.MapMcp("/mcp");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();