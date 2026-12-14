using API.Middleware;
using Core.Entities;
using Core.Interfaces;
using Infrastructure.Data;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Ajout des services pour les contrôleurs
builder.Services.AddControllers();


// Enregistrement du StoreContext avec SQL Server
builder.Services.AddDbContext<StoreContext>(opt =>
{
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Enregistrement du repository avec une durée de vie "Scoped"
builder.Services.AddScoped<IProductRepository, ProductRepository>();

builder.Services.AddScoped<ICouponService, CouponService>();

// Enregistrement du référentiel générique en mode Scoped
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// 1. Ajout du service CORS dans les services
builder.Services.AddCors();


// Enregistrement de IConnectionMultiplexer en tant que Singleton pour gérer la connexion Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(config =>
{
    // Récupération de la chaîne de connexion depuis appsettings.json
    var connString = builder.Configuration.GetConnectionString("Redis") 
                     ?? throw new InvalidOperationException("Cannot get Redis connection string.");
    
    // Configuration et connexion à Redis
    var configuration = ParseRedisConnectionString(connString);
    return ConnectionMultiplexer.Connect(configuration);
});

// Enregistrement du service de panier en tant que Singleton
builder.Services.AddSingleton<ICartService, CartService>();

builder.Services.AddSingleton<IResponseCacheService, ResponseCacheService>();

// Ajout de l'authentification et de l'identité
builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<AppUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<StoreContext>();

builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IOrderService, OrderService>();


// Configuration du cookie d'application (pour Identity / cookie auth)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    // Lax : le front appelle l'API en same-origin (proxy /api) ; compatible iOS Safari
    options.Cookie.SameSite = SameSiteMode.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.SlidingExpiration = true;

    // API : renvoyer 401/403 au lieu d'une redirection 302 vers /Account/Login
    options.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

var app = builder.Build();


// Prise en compte des en-têtes transmis par le proxy Render (schéma HTTPS et IP d'origine)
var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedOptions.KnownNetworks.Clear();
forwardedOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedOptions);



// Pipeline de requêtes HTTP
app.UseMiddleware<ExceptionMiddleware>();


// Lecture des origines CORS depuis la configuration / variables d'environnement
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];


// Configuration CORS spécifique pour autoriser Angular (ports 4200 en HTTP et HTTPS)
app.UseCors(x => x.AllowAnyHeader().AllowAnyMethod().AllowCredentials()
    .WithOrigins(corsOrigins));


app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();

// Mappage automatique des endpoints d'identité .NET (Register, Login, etc.)
// et Regroupement des points de terminaison d'identité sous le préfixe /api
app.MapGroup("api").MapIdentityApi<AppUser>();

try
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<StoreContext>();
    var userManager = services.GetRequiredService<UserManager<AppUser>>();
    
    // Applique automatiquement les migrations en attente et crée la BDD si elle n'existe pas
    await context.Database.MigrateAsync();
    
    // Injecte les données initiales du fichier JSON
    await StoreContextSeed.SeedAsync(context, userManager);
}
catch (Exception ex)
{
    Console.WriteLine(ex);
    throw;
}

app.Run();


static ConfigurationOptions ParseRedisConnectionString( string connString)
{
    if (!connString.StartsWith("redis://"))
    {
        return ConfigurationOptions.Parse(connString, true);
    }

    var uri = new Uri(connString);
    var options = new ConfigurationOptions
    {
        EndPoints = { { uri.Host, uri.Port } },
        AbortOnConnectFail = false
    };

    if (!string.IsNullOrEmpty(uri.UserInfo))
    {
        var parts = uri.UserInfo.Split(':', 2);

        if (parts.Length == 2)
        {
            if (!string.IsNullOrEmpty(parts[0]))
            {
                options.User = parts[0];
            }
            options.Password = parts[1];
        }
        else if (!string.IsNullOrEmpty(parts[0]))
        {
            options.Password = parts[0];
        }
    }

    return options;
}
