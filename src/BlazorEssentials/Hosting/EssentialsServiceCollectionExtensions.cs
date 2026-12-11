using BlazorEssentials.Interop;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BlazorEssentials;

public static class EssentialsServiceCollectionExtensions
{
	/// <summary>
	/// Registers every BlazorEssentials service as a singleton, so components can <c>@inject IGeolocation</c> and so on,
	/// and starts loading the essentials JavaScript module so the first async call rarely waits for it.
	/// </summary>
	/// <remarks>
	/// Injected services and the static facades (<c>Preferences.Default</c>, <c>Geolocation.GetLocationAsync()</c>, …)
	/// are the same instances, so state and event subscriptions are shared whichever way they're reached. A service
	/// registered before this call is kept.
	/// </remarks>
	public static IServiceCollection AddEssentials(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		// App model
		services.TryAddSingleton(_ => AppInfo.Default);
		services.TryAddSingleton(_ => VersionTracking.Default);
		services.TryAddSingleton(_ => Browser.Default);
		services.TryAddSingleton(_ => Launcher.Default);
		services.TryAddSingleton(_ => Map.Default);

		// Devices
		services.TryAddSingleton(_ => DeviceInfo.Default);
		services.TryAddSingleton(_ => DeviceDisplay.Default);
		services.TryAddSingleton(_ => Battery.Default);
		services.TryAddSingleton(_ => Vibration.Default);
		services.TryAddSingleton(_ => HapticFeedback.Default);

		// Storage
		services.TryAddSingleton(_ => Preferences.Default);
		services.TryAddSingleton(_ => FileSystem.Default);
		services.TryAddSingleton(_ => FilePicker.Default);

		// Networking, data transfer & communication
		services.TryAddSingleton(_ => Connectivity.Default);
		services.TryAddSingleton(_ => Clipboard.Default);
		services.TryAddSingleton(_ => Share.Default);
		services.TryAddSingleton(_ => Email.Default);
		services.TryAddSingleton(_ => PhoneDialer.Default);
		services.TryAddSingleton(_ => Sms.Default);
		services.TryAddSingleton(_ => Contacts.Default);

		// Sensors & location
		services.TryAddSingleton(_ => Geolocation.Default);
		services.TryAddSingleton(_ => Accelerometer.Default);
		services.TryAddSingleton(_ => Gyroscope.Default);
		services.TryAddSingleton(_ => Magnetometer.Default);
		services.TryAddSingleton(_ => OrientationSensor.Default);
		services.TryAddSingleton(_ => Compass.Default);

		// Media & accessibility
		services.TryAddSingleton(_ => TextToSpeech.Default);
		services.TryAddSingleton(_ => MediaPicker.Default);
		services.TryAddSingleton(_ => SemanticScreenReader.Default);

		if (OperatingSystem.IsBrowser())
			EssentialsJs.WhenLoaded(static () => { });

		return services;
	}
}
