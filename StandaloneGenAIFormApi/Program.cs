using StandaloneGenAIFormApi.Services;
using StandaloneGenAIFormApi.Services.Llm;

var builder = WebApplication.CreateBuilder(args);

// ✅ Controllers
builder.Services.AddControllers();

// ✅ Swagger registration (MANDATORY)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ✅ LLM configuration
builder.Services.Configure<CommonLlmOptions>(
    builder.Configuration.GetSection("LLM"));

// ✅ Services
builder.Services.AddSingleton<CommonLlmClient>();
builder.Services.AddSingleton<LlmSemanticService>();
builder.Services.AddSingleton<ExcelFormReader>();
builder.Services.AddSingleton<WordFormReader>();

var app = builder.Build();

// ✅ Swagger middleware (MANDATORY)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();