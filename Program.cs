using System.Net.Http.Headers;
using eBay.ApiClient.Auth.OAuth2;
using eBay.ApiClient.Auth.OAuth2.Model;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddCors();
CredentialUtil.Load("./ebay-config.yaml");

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseCors(o =>
{
    o.AllowAnyOrigin();
    o.AllowAnyHeader();
    o.AllowAnyMethod();
});

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.MapGet("/GetApplicationToken", () =>
{
    var scopes = new List<string>() { "https://api.ebay.com/oauth/api_scope" };
    var auth = new OAuth2Api();

    var response = auth.GetApplicationToken(OAuthEnvironment.SANDBOX, scopes);

    return response.AccessToken.Token;
});

app.MapGet("/GetUserCode", () =>
{
    var scopes = new List<string>() { "https://api.ebay.com/oauth/api_scope", "https://api.ebay.com/oauth/api_scope/sell.inventory.readonly", "https://api.ebay.com/oauth/api_scope/sell.inventory" };
    var auth = new OAuth2Api();

    var redirectUrl = auth.GenerateUserAuthorizationUrl(OAuthEnvironment.SANDBOX, scopes, "My State");

    return redirectUrl;
});

app.MapGet("/ExchangeCodeForToken", async (string code, string state) =>
{
    var auth = new OAuth2Api();
    var token = auth.ExchangeCodeForAccessToken(OAuthEnvironment.SANDBOX, code);
    var client = new HttpClient();

    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken.Token);
    client.DefaultRequestHeaders.Add("Accept", "application/json");


    var response = await client.GetAsync("https://api.sandbox.ebay.com/sell/inventory/v1/inventory_item?limit=2&offset=0");
    return response.Content.ReadFromJsonAsync<EbayItem>();
});

app.MapGet("/items", async (string token) =>
{
    var client = new HttpClient();
    client.DefaultRequestHeaders.Add("Authorization:Bearer", token);
    client.DefaultRequestHeaders.Add("Accept", "application/json");

    var response = await client.GetAsync("https://api.sandbox.ebay.com/sell/inventory/v1/inventory_item?limit=2&offset=0");
    return response;
});

app.Run();

public class EbayItem
{
    public string? Href { get; set; }
    public int Size { get; set; }
    public int Total { get; set; }
    public int Limit { get; set; }
    public InventoryItem[] InventoryItems { get; set; } = [];
}

public class ItemAvailablility
{
    public LocationAvailability? PickupAtLocationAvailability { get; set; }
    public ShipAvailability? ShipToLocationAvailability { get; set; }
}

public class LocationAvailability
{
    public int Quantity { get; set; }
}

public class ShipAvailability
{
    public int Quantity { get; set; }
}

public class InventoryItem
{
    public string? Sku { get; set; }

    public ItemAvailablility Availability { get; set; } = new();
}
