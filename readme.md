# BlazorEssentials

Device and platform APIs for **Blazor WebAssembly on .NET 11**: preferences, device and app info, display, battery,
connectivity, clipboard, sharing, email/SMS/phone, contacts, geolocation, motion sensors, text-to-speech, file and
media picking, and more. Everything runs on the browser's Web APIs.

The API is shaped like .NET MAUI Essentials, so code and habits carry over. There's **no dependency on MAUI**,
though: the library has its own interfaces and types in a single `BlazorEssentials` namespace.

## Setup

Reference `src/BlazorEssentials` (or the package), then register the essentials in `Program.cs`:

```csharp
using BlazorEssentials;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddEssentials();

await builder.Build().RunAsync();
```

`AddEssentials()` registers every essential as a singleton and starts loading the library's JavaScript module
(`_content/BlazorEssentials/blazor-essentials.js`, picked up automatically as a static web asset). You don't need any
`<script>` tag.

Add `@using BlazorEssentials` to `_Imports.razor`.

## Inject or use static

Each essential comes in two forms, and both reach **the same instance**, so state and event subscriptions are shared.

**Inject** the interface:

```razor
@inject IGeolocation Geo

<button @onclick="Locate">Where am I?</button>

@code {
    async Task Locate()
    {
        var location = await Geo.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.High));
    }
}
```

**Static**: call the facade directly, as in MAUI (`Preferences.Get(...)`, or `Preferences.Default` for the instance):

```csharp
Preferences.Set("theme", "dark");
var theme = Preferences.Get("theme", "light");

DeviceDisplay.MainDisplayInfoChanged += (_, e) => Console.WriteLine(e.DisplayInfo);
await Clipboard.SetTextAsync("Hello");
```

You can also use `using static` to bring a facade's members into scope:

```razor
@using static BlazorEssentials.SemanticScreenReader

<button @onclick='() => Announce("Saved")'>Save</button>
```

> Name a page or component `Location`, `Media` and so on, and it hides the library type with the same name. The
> sample's pages use a `Page` suffix for that reason.

## What's included

| Area | Static / Interface | Browser API | Notes |
|---|---|---|---|
| App info | `AppInfo` / `IAppInfo` | Entry assembly, `prefers-color-scheme`, `dir` | |
| Version tracking | `VersionTracking` / `IVersionTracking` | Preferences | |
| Browser | `Browser` / `IBrowser` | `window.open` | Always opens a new tab |
| Launcher | `Launcher` / `ILauncher` | `window.open`, navigation, download | Files are offered as downloads |
| Map | `Map` / `IMap` | OpenStreetMap / Google Maps links | |
| Device info | `DeviceInfo` / `IDeviceInfo` | User agent, `pointer` media query | Model = browser, Name = OS |
| Display | `DeviceDisplay` / `IDeviceDisplay` | `screen`, `devicePixelRatio`, Screen Wake Lock | `KeepScreenOn` uses a wake lock |
| Battery | `Battery` / `IBattery` | Battery Status API | Chromium only |
| Vibration | `Vibration` / `IVibration` | `navigator.vibrate` | Android browsers |
| Haptics | `HapticFeedback` / `IHapticFeedback` | `navigator.vibrate` | Android browsers |
| Preferences | `Preferences` / `IPreferences` | `localStorage` | Survives reloads |
| File system | `FileSystem` / `IFileSystem` | WASM in-memory FS, `fetch` | App data/cache are cleared on reload |
| File picker | `FilePicker` / `IFilePicker` | `<input type="file">` | Call from a user gesture |
| Connectivity | `Connectivity` / `IConnectivity` | `navigator.onLine`, Network Information | |
| Clipboard | `Clipboard` / `IClipboard` | Async Clipboard API | Reading needs permission |
| Share | `Share` / `IShare` | Web Share API | Falls back to clipboard (text) or download (files) |
| Email | `Email` / `IEmail` | `mailto:` | No attachments |
| SMS | `Sms` / `ISms` | `sms:` | |
| Phone dialer | `PhoneDialer` / `IPhoneDialer` | `tel:` | |
| Contacts | `Contacts` / `IContacts` | Contact Picker API | Chrome on Android; pick only |
| Geolocation | `Geolocation` / `IGeolocation` | Geolocation API | https or localhost |
| Accelerometer | `Accelerometer` / `IAccelerometer` | `devicemotion` | Includes shake detection |
| Gyroscope | `Gyroscope` / `IGyroscope` | `devicemotion` | |
| Magnetometer | `Magnetometer` / `IMagnetometer` | Generic Sensor API | Chromium, often behind a flag |
| Orientation | `OrientationSensor` / `IOrientationSensor` | `deviceorientation` | Quaternion |
| Compass | `Compass` / `ICompass` | `deviceorientationabsolute` / `webkitCompassHeading` | Optional low-pass filter |
| Text-to-speech | `TextToSpeech` / `ITextToSpeech` | Web Speech API | |
| Media picker | `MediaPicker` / `IMediaPicker` | `<input type="file" capture>` | Capture on touch devices |
| Screen reader | `SemanticScreenReader` / `ISemanticScreenReader` | `aria-live` region | |

Unsupported features throw `FeatureNotSupportedException`. Denied permissions throw `PermissionException`.

### Left out

The source library has a few essentials that browsers can't support at all, where the implementation only throws.
They aren't carried over: **Flashlight, Screenshot, Barometer, Geocoding, App Actions, Secure Storage** (browsers have
no OS-protected secret store). For the same reason, `IContacts.GetAllAsync` and `IBattery`'s energy-saver members are
gone too.

## Browser notes

- **Blazor WebAssembly only.** The library calls the browser through `[JSImport]`. It won't work in Blazor Server or
  during server prerendering.
- File, media and contact pickers, share, and (on iOS) motion sensors need a **user gesture**, so call them from a
  click handler.
- Picked files are copied into the WebAssembly in-memory file system, so `FileResult.FullPath` works with `System.IO`.
  They're gone when the page reloads.
- Desktop browsers often expose the motion sensor APIs with no hardware behind them. Chromium says so with a single
  empty event, so there `IsSupported` is false and a started sensor stops itself. Where the browser can't tell yet
  (iOS before the motion permission prompt, desktop Safari), `IsSupported` is true and readings may never arrive.

## Sample

`samples/BlazorEssentials.Sample` is a standalone, self-hosted Blazor WebAssembly app with a page for each area. It
shows both injection (Storage, Location, Speech & Media) and static use (Device & App, Sensors, Communication).

```sh
dotnet run --project samples/BlazorEssentials.Sample
```

## Where this comes from

The browser implementations are extracted from **`Platform.Maui.Essentials.Web`** (package `Platform.Maui.Web.Essentials`)
in the [mauiplatforms](https://github.com/shinyorg/mauiplatforms) repository (`src/Platform.Maui.Essentials.Web`),
plus `WebAppInfo` and the module loader (`WebAssets`) from `src/Platform.Maui.Web`:

| BlazorEssentials | Extracted from |
|---|---|
| `wwwroot/blazor-essentials.js` | `Platform.Maui.Essentials.Web/wwwroot/maui-web-essentials.js` (plus a new `announce` export) |
| `Interop/EssentialsJs.cs` | `Platform.Maui.Essentials.Web/Interop/EssentialsJs.cs`, `Platform.Maui.Web/Platform/WebAssets.cs` |
| `ApplicationModel/*` | `Platform.Maui.Essentials.Web/AppModel/WebAppModel.cs`, `Platform.Maui.Web/Platform/WebAppInfo.cs` |
| `Devices/*` | `Platform.Maui.Essentials.Web/Devices/*` |
| `Storage/*` | `Platform.Maui.Essentials.Web/Storage/*` |
| `Networking/Connectivity.cs` | `Platform.Maui.Essentials.Web/Networking/WebConnectivity.cs` |
| `DataTransfer/*` | `Platform.Maui.Essentials.Web/DataTransfer/WebDataTransfer.cs` |
| `Communication/*` | `Platform.Maui.Essentials.Web/Communication/WebCommunication.cs` |
| `Sensors/*` | `Platform.Maui.Essentials.Web/Sensors/*` |
| `Media/*` | `Platform.Maui.Essentials.Web/Media/WebMedia.cs` |
| `Accessibility/SemanticScreenReader.cs` | `Platform.Maui.Essentials.Web/Accessibility/WebSemanticScreenReader.cs` |

Changes from the source:

- **No MAUI dependency.** The interfaces and model types (`Location`, `DisplayInfo`, `FileResult`, `SensorSpeed`, …)
  are re-declared here with the same shape. `Microsoft.Maui.Essentials` on plain net11.0 is a reference assembly whose
  statics throw, so it can't back a Blazor app.
- **Own static facades.** MAUI's facades are bridged by the MAUI host. Here each facade owns a lazily created
  `Default` instance, and `AddEssentials()` registers those same instances in DI.
- **`AddEssentials()` on `IServiceCollection`** replaces `MauiAppBuilder.UseWebEssentials()`. The DI container
  factory that patched captured MAUI facades isn't needed.
- The JS module is loaded from the Razor class library's static web assets rather than a generated `MauiWebAssets`
  class. The screen reader uses the module instead of the MAUI web DOM wrapper.
- `FilePickerFileType` is a plain list of `<input accept>` values (`FilePickerFileType.Pdf`, `new("image/png", ".png")`),
  so the old `WebFilePickerFileTypes` / `WebFilePickerExtensions` workarounds are gone.
- Unsupported essentials are dropped (see above), and `Location.CalculateDistance` is added.
- Motion sensors probe for hardware, so `IsSupported` is false on desktop Chromium instead of reporting the bare API.
