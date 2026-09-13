using Microsoft.EntityFrameworkCore;
using ProvaThesis.API.Data;
using ProvaThesis.API.Options;
using ProvaThesis.API.Repositories;
using ProvaThesis.API.Services;
using ProvaThesis.API.Services.Abstractions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new() { Title = "ProvaThesis API", Version = "v1" }));

builder.Services.Configure<OpenRouterOptions>(builder.Configuration.GetSection(OpenRouterOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddHttpClient("OpenRouter", (sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenRouterOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 5, 300));
});

builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddSingleton<IClassSnippetExtractor, ClassSnippetExtractor>();
builder.Services.AddSingleton<IArchiveExtractionService, ArchiveExtractionService>();
builder.Services.AddScoped<IProjectUploadService, ProjectUploadService>();

builder.Services.AddSingleton<IPromptBuilderService, PromptBuilderService>();
builder.Services.AddSingleton<IAiReviewService, AiReviewService>();
builder.Services.AddScoped<IProjectReviewService, ProjectReviewService>();

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 200L * 1024 * 1024;
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
