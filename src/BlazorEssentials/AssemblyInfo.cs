// BlazorEssentials runs on browser Web APIs through [JSImport], so it works in Blazor WebAssembly only.
// It deliberately carries no [assembly: SupportedOSPlatform("browser")]: that would put a CA1416 warning on every
// call site in apps (a Blazor WebAssembly app isn't marked browser-only), so the library suppresses CA1416 instead.
