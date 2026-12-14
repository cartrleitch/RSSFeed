using Microsoft.EntityFrameworkCore;
using Polly;
using RSSFeed.Server.Data;
using RSSFeed.Server.Services;
using RSSFeed.Server.Models;
using Microsoft.Extensions.Http.Resilience;
using Polly.Timeout;
using System.Net;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddHttpClient<IFeedRefresher, FeedRefresher>(c =>
{
    c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; RSSFeed/1.0)");
    c.Timeout = TimeSpan.FromSeconds(60);
})
    .AddResilienceHandler("feed-fetch", pipeline =>
    {
        pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(2),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            ShouldHandle = args => ValueTask.FromResult(
                args.Outcome.Exception is HttpRequestException or TimeoutRejectedException
                || args.Outcome.Result is
                {
                    StatusCode: HttpStatusCode.NotFound
                or HttpStatusCode.TooManyRequests
                or >= HttpStatusCode.InternalServerError
                })
        });
        pipeline.AddTimeout(TimeSpan.FromSeconds(15));
    });
builder.Services.AddHostedService<FeedRefreshWorker>();

builder.Services.AddIdentityApiEndpoints<ApplicationUser>(o =>
{
    o.SignIn.RequireConfirmedEmail = true;
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 10;
}).AddEntityFrameworkStores<AppDbContext>();

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddTransient<IEmailSender<ApplicationUser>, SmtpEmailSender>();
builder.Services.AddAuthorization();

builder.Services.Configure<YouTubeOptions>(builder.Configuration.GetSection("YouTube"));
builder.Services.AddHttpClient<YouTubeClient>(c => c.BaseAddress = new Uri("https://www.googleapis.com/youtube/v3/"))
    .AddStandardResilienceHandler();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.ExpireTimeSpan = TimeSpan.FromDays(30);
    o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = 403;
        return Task.CompletedTask;
    };
});

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseNpgsql(connectionString);
});

builder.Services.AddScoped<SoloItemImporter>();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = 15,
        Window = TimeSpan.FromMinutes(1),
    }));
});

builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();
var auth = app.MapGroup("/api/auth");
auth.MapIdentityApi<ApplicationUser>().RequireRateLimiting("auth");
auth.MapPost("/logout", async (SignInManager<ApplicationUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.NoContent();
}).RequireAuthorization();

auth.MapPost("/change-password", async (ChangePasswordRequest req, ClaimsPrincipal principal, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager) =>
{
    var user = await userManager.GetUserAsync(principal);
    if (user is null)
    {
        return Results.Unauthorized();
    }
    var result = await userManager.ChangePasswordAsync(user, req.CurrentPassword, req.NewPassword);
    if (!result.Succeeded)
    {
        return Results.ValidationProblem(result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));

    }
    await signInManager.RefreshSignInAsync(user);
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("auth");

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();
