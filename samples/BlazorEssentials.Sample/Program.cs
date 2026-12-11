using BlazorEssentials;
using BlazorEssentials.Sample;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Registers every essential for injection (@inject IGeolocation ...). The static facades work too,
// and both reach the same instances.
builder.Services.AddEssentials();

await builder.Build().RunAsync();
