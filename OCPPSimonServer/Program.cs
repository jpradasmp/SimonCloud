using NLog;
using NLog.Web;
using OCPPSimonServer.Components;
using OCPPSimonServer.Websockets;
using Newtonsoft.Json.Serialization;
using OCPPSimonCore;
using MongoDB.Driver;
using OCPPSimonServer.Mqtt;
using OCPPSimonServer.LifeCycle;



var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
var builder = WebApplication.CreateBuilder(args);

// Instance Name from System Variable set by yml file. If not exists get MachineName
var instanceId = Environment.GetEnvironmentVariable("INSTANCE_ID") ?? Environment.MachineName;
builder.Configuration["Mqtt:ClientId"] = instanceId;

// Limpia proveedores de log y usa NLog
builder.Logging.ClearProviders();
//builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Trace);
builder.Host.UseNLog(); // <-- Integración con NLog

logger.Info("Application OCCP Simon Server is starting up ...");

// Crear un CancellationTokenSource compartido para apagado controlado
// Utilizado por servicio MQTT pero ampliable a otros.
var shutdownCts = new CancellationTokenSource();
builder.Services.AddSingleton(shutdownCts);
builder.Services.AddSingleton<ShutdownManager>(); // Coordinador de tareas


// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Agrega soporte para controladores de API
builder.Services.AddControllers().AddNewtonsoftJson((options) => {
    options.SerializerSettings.ContractResolver = new DefaultContractResolver
    {
        NamingStrategy = null // Mantiene los nombres originales
    };

});

// Registrar el WebSocketManager como singleton
builder.Services.AddSingleton<OCPPSimonServer.Websockets.WebSocketManager>();

//Registrar el client mongo
builder.Services.AddSingleton<IMongoClient>(sp => { 
    var config = sp.GetRequiredService<IConfiguration>();
    var connectionString = config["MongoDb:ConnectionString"];
    return new MongoClient(connectionString);
});
    

// Registrar el OCPPTransactionLogger como singleton
builder.Services.AddSingleton<OCPPSimonCore.OCPPTransactionLogger>(sp => {
    var config = sp.GetRequiredService<IConfiguration>();    
    var databaseName = config["MongoDb:DatabaseName"];
    var persistenceDays = int.Parse(config["MongoDb:PersistenceDays"]!);
    var client = sp.GetRequiredService<IMongoClient>();
    return new OCPPSimonCore.OCPPTransactionLogger(client, databaseName, persistenceDays);
});

//Registrar el servei de consulta
builder.Services.AddSingleton<IOCPPTransactionService, OCPPTransactionService>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var databaseName = config["MongoDb:DatabaseName"];
    var client = sp.GetRequiredService<IMongoClient>();
    return new OCPPSimonCore.OCPPTransactionService(client,databaseName);
});

//Registrar el MQTT
builder.Services.AddSingleton<MQTTService>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();   
    var logger = sp.GetRequiredService<ILogger<MQTTService>>();
    var webSocketManager = sp.GetRequiredService<OCPPSimonServer.Websockets.WebSocketManager>();
    var shutdownManager = sp.GetRequiredService<ShutdownManager>();
    return new MQTTService(config, webSocketManager,shutdownManager, logger,shutdownCts);
});


var app = builder.Build();

var mqttService = app.Services.GetRequiredService<MQTTService>();
await mqttService.StartAsync(); // <<--- AQUÍ



app.UseWebSockets();
app.UseMiddleware<WebSocketMiddleware>();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}



app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();
app.UseAntiforgery();

app.MapControllers();  // Habilita las rutas para los controladores de API


app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Registrar evento de parada del sistema (SIGTERM, etc.)
var appLifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
appLifetime.ApplicationStopping.Register(() =>
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Shutdown requested. Calcel running tasks...");
    shutdownCts.Cancel();
});


app.Run();

