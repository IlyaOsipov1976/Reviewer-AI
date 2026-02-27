using Microsoft.EntityFrameworkCore;
using ReviewerAi.Api;

var builder = WebApplication.CreateBuilder(args);

// Options
builder.Services.Configure<GitHubOptions>(builder.Configuration.GetSection("GitHub"));
builder.Services.Configure<OpenAiOptions>(builder.Configuration.GetSection("OpenAi"));
builder.Services.Configure<ReviewOptions>(builder.Configuration.GetSection("Review"));

// EF Core / PostgreSQL
builder.Services.AddDbContext<ReviewerAiDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

// HTTP clients
builder.Services.AddHttpClient<GitHubAppAuthenticator>();
builder.Services.AddHttpClient<GitHubService>();

// DI registrations
builder.Services.AddSingleton<IWebhookValidator, WebhookValidator>();
builder.Services.AddSingleton<IGitHubAppAuthenticator>(sp =>
    sp.GetRequiredService<GitHubAppAuthenticator>());
builder.Services.AddScoped<IGitHubService>(sp =>
{
    var auth = sp.GetRequiredService<IGitHubAppAuthenticator>();
    var logger = sp.GetRequiredService<ILogger<GitHubService>>();
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient(nameof(GitHubService));
    return new GitHubService(auth, logger, client);
});
builder.Services.AddSingleton<IDiffParser, DiffParser>();
builder.Services.AddSingleton<IDiffChunker, DiffChunker>();
builder.Services.AddScoped<IOpenAiReviewService, OpenAiReviewService>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IReviewPipeline, ReviewPipeline>();

// Health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ReviewerAiDbContext>("postgres");

var app = builder.Build();

// Auto-migrate on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReviewerAiDbContext>();
    await db.Database.MigrateAsync();
}

app.MapWebhookEndpoints();
app.MapHealthChecks("/health/ready");

app.Run();

// Make Program accessible for integration tests
public partial class Program { }
