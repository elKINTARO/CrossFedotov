using Web.Components;
using Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Blazor Web App у режимі Interactive Server: компоненти виконуються тут, на сервері Web,
// а браузер отримує зміни інтерфейсу через SignalR.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Типізований HttpClient: базова адреса Api лише в конфігурації (Api:BaseUrl), жодного localhost у коді сторінок.
// На тижні 14 адресу перевизначить змінна середовища Api__BaseUrl.
string apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Не задано Api:BaseUrl в appsettings.json.");
builder.Services.AddHttpClient<OrdersApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();