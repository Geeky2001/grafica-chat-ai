using Microsoft.Extensions.AI;
using GraficaChat.Components;
using GraficaChat.Services;
using GraficaChat.Services.Ingestion;
using GraficaChat.Services.Meta;
using OpenAI;
using System.ClientModel;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Blazor (Server)
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// HttpClient (utile per pagine che chiamano l'endpoint /api/python/run)
builder.Services.AddHttpClient();

// === GitHub Models / OpenAI client ===
// Imposta il token in user-secrets: dotnet user-secrets set GitHubModels:Token YOUR-GITHUB-TOKEN
var credential = new ApiKeyCredential(
    builder.Configuration["GitHubModels:Token"]
    ?? throw new InvalidOperationException("Missing configuration: GitHubModels:Token. See the README for details.")
);
var openAIOptions = new OpenAIClientOptions()
{
    Endpoint = new Uri("https://models.inference.ai.azure.com")
};
var ghModelsClient = new OpenAIClient(credential, openAIOptions);
var chatClient = ghModelsClient.GetChatClient("gpt-4o-mini").AsIChatClient();
var embeddingGenerator = ghModelsClient.GetEmbeddingClient("text-embedding-3-small").AsIEmbeddingGenerator();

// === Vector store (Sqlite) ===
var vectorStorePath = Path.Combine(AppContext.BaseDirectory, "vector-store.db");
var vectorStoreConnectionString = $"Data Source={vectorStorePath}";
builder.Services.AddSqliteCollection<string, IngestedChunk>("data-graficachat-chunks", vectorStoreConnectionString);
builder.Services.AddSqliteCollection<string, IngestedDocument>("data-graficachat-documents", vectorStoreConnectionString);

// === Servizi interni ===
builder.Services.AddScoped<DataIngestor>();
builder.Services.AddSingleton<SemanticSearch>();
builder.Services.AddChatClient(chatClient).UseFunctionInvocation().UseLogging();
builder.Services.AddEmbeddingGenerator(embeddingGenerator);
builder.Services.AddSingleton<ChatStateService>(); // Servizio per salvare lo stato della Chat AI

// === Mini-kernel Python ===
// Config in appsettings.Development.json:
// "Python": { "Exe": "py", "Args": "-3.13" }  // oppure path completo a python.exe
builder.Services.Configure<PythonRunnerOptions>(builder.Configuration.GetSection("Python"));
builder.Services.AddSingleton<PythonRunner>();

// === Meta Graph API Services ===
// Config in appsettings.json o user-secrets:
// "Meta": { "AccessToken": "YOUR-TOKEN", "AdAccountId": "act_YOUR-ID" }
builder.Services.AddHttpClient<MetaGraphApiClient>();
builder.Services.AddSingleton<MetaInsightsService>();

var app = builder.Build();

// === Pipeline HTTP ===
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();

// Static files dal progetto (wwwroot)
app.UseStaticFiles();

// Static files per i grafici (cartella esterna -> /pyplots)
// Evita che l'hot reload di wwwroot resetti la pagina quando salviamo PNG
var plotsDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "GraficaChat", "pyplots");
Directory.CreateDirectory(plotsDir);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(plotsDir),
    RequestPath = "/pyplots"
});

app.UseAntiforgery();

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode();

// === Endpoint API: esegue codice Python e ritorna stdout/stderr + immagini ===
app.MapPost("/api/python/run", async (PythonRunner runner, HttpContext ctx) =>
{
    using var reader = new StreamReader(ctx.Request.Body);
    var body = await reader.ReadToEndAsync();

    var json = System.Text.Json.JsonDocument.Parse(body);
    var code = json.RootElement.GetProperty("code").GetString() ?? "";

    var res = await runner.RunAsync(code);
    return Results.Json(res);
});

// === Ingestion PDF dalla cartella wwwroot/Data ===
// Attenzione: assicurati che i contenuti siano fidati (rischio prompt injection).
await DataIngestor.IngestDataAsync(
    app.Services,
    new PDFDirectorySource(Path.Combine(app.Environment.WebRootPath, "Data"))
);

app.Run();
