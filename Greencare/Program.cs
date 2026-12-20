using Greencare.Components;
using Greencare.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Blazor components
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Existing GreenCare business database
builder.Services.AddDbContext<GreencareContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("GreencareContext")));

// Identity database
builder.Services.AddDbContext<ApplicationIdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("GreencareContext"),
        sqlOptions => sqlOptions.MigrationsHistoryTable(
            "__IdentityMigrationsHistory")));

// Identity authentication and roles
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationIdentityDbContext>()
.AddDefaultTokenProviders();

// Authentication and authorization
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Cookie settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

var app = builder.Build();

// HTTP pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute(
    "/not-found",
    createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();

// Administrator login endpoint
app.MapPost("/account/login", async (
    HttpContext httpContext,
    SignInManager<IdentityUser> signInManager,
    UserManager<IdentityUser> userManager) =>
{
    var form = await httpContext.Request.ReadFormAsync();

    var email = form["email"].ToString();
    var password = form["password"].ToString();

    if (string.IsNullOrWhiteSpace(email) ||
        string.IsNullOrWhiteSpace(password))
    {
        return Results.Redirect("/login?error=1");
    }

    var user = await userManager.FindByEmailAsync(email);

    if (user == null ||
        !await userManager.IsInRoleAsync(user, "Administrator"))
    {
        return Results.Redirect("/login?error=1");
    }

    var result = await signInManager.PasswordSignInAsync(
        user,
        password,
        isPersistent: false,
        lockoutOnFailure: true);

    if (!result.Succeeded)
    {
        return Results.Redirect("/login?error=1");
    }

    return Results.Redirect("/dashboard");
})
.AllowAnonymous();

// Administrator logout endpoint
app.MapPost("/account/logout", async (
    SignInManager<IdentityUser> signInManager) =>
{
    await signInManager.SignOutAsync();

    return Results.Redirect("/login");
})
.RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Create Administrator role and account
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider,
        app.Configuration);
}

app.Run();