using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QueeProject.Models.Entities;
using QueeProject.Services;
using QueeProject.Data;

var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────
// DATABASE
// ─────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ─────────────────────────────
// IDENTITY
// ─────────────────────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ─────────────────────────────
// MVC + SIGNALR
// ─────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

// ─────────────────────────────
// BACKGROUND SERVICES
// ─────────────────────────────
builder.Services.AddHostedService<AbsenceCheckService>();
builder.Services.AddHostedService<DailyResetService>();

// ─────────────────────────────
// APPLICATION SERVICES
// ─────────────────────────────
builder.Services.AddScoped<IReservationValidationService, ReservationValidationService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IQueueNotificationService, QueueNotificationService>();
builder.Services.AddScoped<IAuditService, AuditService>();

// ─────────────────────────────
// EMAIL (SMTP - Gmail)
// ─────────────────────────────
builder.Services.AddScoped<IEmailService, EmailService>();

// ─────────────────────────────
// HTTP + CONTEXT
// ─────────────────────────────
builder.Services.AddHttpContextAccessor();

// ─────────────────────────────
// COOKIE AUTH
// ─────────────────────────────
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

// ─────────────────────────────
// MIDDLEWARE
// ─────────────────────────────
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

// ─────────────────────────────
// ROUTING
// ─────────────────────────────
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<QueeProject.Hubs.QueeHub>("/queueHub");

// ─────────────────────────────
// SEED DATA (ROLES + USERS)
// ─────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

    // Create roles
    string[] roles = { "Admin", "Agent" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // ───────── ADMIN ─────────
    var adminEmail = "admin@gmail.com";

    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "Administrateur",
            EmailConfirmed = true,
            Role = UserRole.Admin
        };

        var adminPassword = configuration["DefaultAdminPassword"];

        if (string.IsNullOrEmpty(adminPassword))
            throw new Exception("DefaultAdminPassword manquant !");

        var result = await userManager.CreateAsync(admin, adminPassword);

        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }

    // ───────── AGENT ─────────
    var agentEmail = "agent@gmail.com";

    if (await userManager.FindByEmailAsync(agentEmail) == null)
    {
        var agent = new ApplicationUser
        {
            UserName = agentEmail,
            Email = agentEmail,
            FullName = "Agent",
            EmailConfirmed = true,
            Role = UserRole.Agent
        };

        var agentPassword = configuration["DefaultAgentPassword"] ?? "Agent@123";

        var result = await userManager.CreateAsync(agent, agentPassword);

        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(agent, "Agent");
        }
    }
}

app.Run();