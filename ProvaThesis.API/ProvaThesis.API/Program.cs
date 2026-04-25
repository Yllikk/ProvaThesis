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

builder.Services.Configure<ProjectStorageOptions>(builder.Configuration.GetSection(ProjectStorageOptions.SectionName));

var sqlitePath = Path.Combine(builder.Environment.ContentRootPath, "Data", "app.db");
Directory.CreateDirectory(Path.GetDirectoryName(sqlitePath)!);
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite($"Data Source={sqlitePath}"));

builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddSingleton<ICodeChunkingService, CodeChunkingService>();
builder.Services.AddSingleton<IFileClassificationService, FileClassificationService>();
builder.Services.AddSingleton<IArchiveExtractionService, ArchiveExtractionService>();
builder.Services.AddScoped<IProjectUploadService, ProjectUploadService>();

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 200L * 1024 * 1024;
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
