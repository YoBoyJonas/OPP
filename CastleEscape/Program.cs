using CastleEscape;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddSingleton<GameSession>();
builder.Services.AddSingleton<SignalRClientChannel>();
builder.Services.AddSingleton<PollingBufferChannel>();
builder.Services.AddSingleton<GameFacade>();
builder.Services.AddHostedService<GameLoopService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapHub<GameHub>("/game");
GameplayEndpoints.Map(app);

// Azure containers set PORT, everywhere else the default http://localhost:5000 is used
string port = Environment.GetEnvironmentVariable("PORT");
app.Run(string.IsNullOrEmpty(port) ? null : "http://0.0.0.0:" + port);
