using EmployeeCrm.Client;
using EmployeeCrm.Data;
using Microsoft.AspNetCore.Components.WebAssembly.Server;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using MudBlazor.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using EmployeeCrm.Client.Services.Api;
using EmployeeCrm.Client.Services.Clients;
using EmployeeCrm.Components;
using EmployeeCrm.Client.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Components.Authorization;
using EmployeeCrm.Services.Abstract;
using EmployeeCrm.Services.Concrete;
using EmployeeCrm.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMudServices();
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient("ServerAPI", (sp, client) =>
{
    var ctx = sp.GetRequiredService<IHttpContextAccessor>().HttpContext!;
    var baseUri = $"{ctx.Request.Scheme}://{ctx.Request.Host}{ctx.Request.PathBase}/";
    client.BaseAddress = new Uri(baseUri);
});

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddQuickGridEntityFrameworkAdapter();

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("ServerAPI"));
builder.Services.AddScoped<EmployeesApi>();
builder.Services.AddScoped<EmployeesClient>();
builder.Services.AddScoped<DepartmentsApi>();
builder.Services.AddScoped<DepartmentClientService>();
builder.Services.AddScoped<IEmployeeFileService, EmployeeFileService>();

builder.Services.AddScoped<LoginApi>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IChatService, ChatService>();
// Provide a server-side AuthenticationStateProvider for prerender/SSR
builder.Services.AddScoped<AuthenticationStateProvider, ServerAnonymousAuthStateProvider>();
// EmployeeTableService is a client-side (WASM) service; register it in EmployeeCrm.Client/Program.cs instead.
// App services
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<ILoginService, LoginService>();

var jwtKey = builder.Configuration["Auth:Jwt:Key"] ?? "change-me";
var jwtIssuer = builder.Configuration["Auth:Jwt:Issuer"] ?? "EmployeeCrm";
var jwtAudience = builder.Configuration["Auth:Jwt:Audience"] ?? "EmployeeCrm";
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
});
var app = builder.Build();

if (app.Environment.IsDevelopment())
{

    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseMigrationsEndPoint();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(EmployeeCrm.Client._Imports).Assembly); 

app.Run();