using System.Globalization;

namespace BlazorEssentials;

public enum NavigationMode
{
	None,
	Default,
	Bicycling,
	Driving,
	Transit,
	Walking,
}

public class MapLaunchOptions
{
	/// <summary>A label for the location; kept for API parity (web map links ignore it).</summary>
	public string? Name { get; set; }

	/// <summary>Anything but <see cref="NavigationMode.None"/> asks for directions to the location.</summary>
	public NavigationMode NavigationMode { get; set; } = NavigationMode.None;
}

/// <summary>A postal address.</summary>
public class Placemark
{
	public string? Thoroughfare { get; set; }

	public string? Locality { get; set; }

	public string? AdminArea { get; set; }

	public string? PostalCode { get; set; }

	public string? CountryName { get; set; }
}

/// <summary>Opens a location or address in a web map.</summary>
public interface IMap
{
	Task OpenAsync(double latitude, double longitude, MapLaunchOptions? options = null);

	Task OpenAsync(Placemark placemark, MapLaunchOptions? options = null);

	Task OpenAsync(Location location, MapLaunchOptions? options = null)
		=> OpenAsync(location.Latitude, location.Longitude, options);
}

/// <summary>Static access to <see cref="IMap"/>.</summary>
public static class Map
{
	static IMap? _default;

	public static IMap Default => _default ??= new MapImplementation(Browser.Default);

	public static Task OpenAsync(double latitude, double longitude, MapLaunchOptions? options = null) => Default.OpenAsync(latitude, longitude, options);

	public static Task OpenAsync(Placemark placemark, MapLaunchOptions? options = null) => Default.OpenAsync(placemark, options);

	public static Task OpenAsync(Location location, MapLaunchOptions? options = null) => Default.OpenAsync(location, options);
}

/// <summary>Maps open in OpenStreetMap, or Google Maps when directions are requested.</summary>
sealed class MapImplementation(IBrowser browser) : IMap
{
	public Task OpenAsync(double latitude, double longitude, MapLaunchOptions? options = null)
		=> browser.OpenAsync(BuildUri(latitude, longitude, options), BrowserLaunchMode.External);

	public Task OpenAsync(Placemark placemark, MapLaunchOptions? options = null)
		=> browser.OpenAsync(BuildUri(placemark, options), BrowserLaunchMode.External);

	static Uri BuildUri(double latitude, double longitude, MapLaunchOptions? options)
	{
		var lat = latitude.ToString(CultureInfo.InvariantCulture);
		var lon = longitude.ToString(CultureInfo.InvariantCulture);
		if (options is { NavigationMode: not NavigationMode.None })
			return new Uri($"https://www.google.com/maps/dir/?api=1&destination={lat},{lon}&travelmode={TravelMode(options.NavigationMode)}");
		return new Uri($"https://www.openstreetmap.org/?mlat={lat}&mlon={lon}#map=16/{lat}/{lon}");
	}

	static Uri BuildUri(Placemark placemark, MapLaunchOptions? options)
	{
		ArgumentNullException.ThrowIfNull(placemark);
		var address = string.Join(", ", new[]
		{
			placemark.Thoroughfare, placemark.Locality, placemark.AdminArea, placemark.PostalCode, placemark.CountryName,
		}.Where(s => !string.IsNullOrWhiteSpace(s)));
		var query = Uri.EscapeDataString(address);
		if (options is { NavigationMode: not NavigationMode.None })
			return new Uri($"https://www.google.com/maps/dir/?api=1&destination={query}&travelmode={TravelMode(options.NavigationMode)}");
		return new Uri($"https://www.openstreetmap.org/search?query={query}");
	}

	static string TravelMode(NavigationMode mode) => mode switch
	{
		NavigationMode.Walking => "walking",
		NavigationMode.Bicycling => "bicycling",
		NavigationMode.Transit => "transit",
		_ => "driving",
	};
}
