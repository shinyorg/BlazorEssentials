using System.Runtime.InteropServices.JavaScript;
using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum GeolocationAccuracy
{
	Default,
	Lowest,
	Low,
	Medium,
	High,
	Best,
}

public enum GeolocationError
{
	PositionUnavailable,
	Unauthorized,
}

/// <summary>A position on the earth.</summary>
public class Location
{
	public Location() { }

	public Location(double latitude, double longitude)
	{
		Latitude = latitude;
		Longitude = longitude;
		Timestamp = DateTimeOffset.UtcNow;
	}

	public Location(double latitude, double longitude, DateTimeOffset timestamp)
	{
		Latitude = latitude;
		Longitude = longitude;
		Timestamp = timestamp;
	}

	public double Latitude { get; set; }

	public double Longitude { get; set; }

	public DateTimeOffset Timestamp { get; set; }

	/// <summary>Metres above the WGS84 ellipsoid, when known.</summary>
	public double? Altitude { get; set; }

	/// <summary>Horizontal accuracy in metres.</summary>
	public double? Accuracy { get; set; }

	/// <summary>Altitude accuracy in metres.</summary>
	public double? VerticalAccuracy { get; set; }

	/// <summary>Speed in metres per second.</summary>
	public double? Speed { get; set; }

	/// <summary>Heading in degrees clockwise from true north.</summary>
	public double? Course { get; set; }

	/// <summary>Great-circle distance in kilometres (haversine).</summary>
	public double CalculateDistance(Location other)
	{
		ArgumentNullException.ThrowIfNull(other);
		const double EarthRadiusKm = 6371.0088;
		static double Rad(double degrees) => degrees * Math.PI / 180;
		var dLat = Rad(other.Latitude - Latitude);
		var dLon = Rad(other.Longitude - Longitude);
		var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Rad(Latitude)) * Math.Cos(Rad(other.Latitude)) * Math.Pow(Math.Sin(dLon / 2), 2);
		return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
	}

	public override string ToString() => $"Latitude: {Latitude}, Longitude: {Longitude}, Altitude: {Altitude}, Accuracy: {Accuracy}";
}

public class GeolocationRequest
{
	public GeolocationRequest() { }

	public GeolocationRequest(GeolocationAccuracy accuracy) => DesiredAccuracy = accuracy;

	public GeolocationRequest(GeolocationAccuracy accuracy, TimeSpan timeout)
	{
		DesiredAccuracy = accuracy;
		Timeout = timeout;
	}

	/// <summary>High and Best ask the browser for a high-accuracy fix (GPS where there is one).</summary>
	public GeolocationAccuracy DesiredAccuracy { get; set; } = GeolocationAccuracy.Default;

	/// <summary>How long to wait for a fix; zero or less waits as long as the browser does.</summary>
	public TimeSpan Timeout { get; set; }
}

public class GeolocationListeningRequest
{
	public GeolocationListeningRequest() { }

	public GeolocationListeningRequest(GeolocationAccuracy accuracy) => DesiredAccuracy = accuracy;

	public GeolocationAccuracy DesiredAccuracy { get; set; } = GeolocationAccuracy.Default;
}

public class GeolocationLocationChangedEventArgs(Location location) : EventArgs
{
	public Location Location { get; } = location;
}

public class GeolocationListeningFailedEventArgs(GeolocationError error) : EventArgs
{
	public GeolocationError Error { get; } = error;
}

/// <summary>
/// Geolocation API. Requires a secure context (https or localhost); the browser prompts for permission on first use
/// and a denial surfaces as <see cref="PermissionException"/>.
/// </summary>
public interface IGeolocation
{
	bool IsEnabled { get; }

	bool IsListeningForeground { get; }

	event EventHandler<GeolocationLocationChangedEventArgs>? LocationChanged;

	event EventHandler<GeolocationListeningFailedEventArgs>? ListeningFailed;

	/// <summary>The last location this app received, or null; browsers keep no cached location for pages.</summary>
	Task<Location?> GetLastKnownLocationAsync();

	/// <summary>Gets the current location; null on timeout or when the position is unavailable.</summary>
	Task<Location?> GetLocationAsync(GeolocationRequest request, CancellationToken cancelToken = default);

	Task<Location?> GetLocationAsync() => GetLocationAsync(new GeolocationRequest());

	Task<bool> StartListeningForegroundAsync(GeolocationListeningRequest request);

	void StopListeningForeground();
}

/// <summary>Static access to <see cref="IGeolocation"/>.</summary>
public static class Geolocation
{
	static IGeolocation? _default;

	public static IGeolocation Default => _default ??= new GeolocationImplementation();

	public static bool IsEnabled => Default.IsEnabled;

	public static bool IsListeningForeground => Default.IsListeningForeground;

	public static event EventHandler<GeolocationLocationChangedEventArgs>? LocationChanged
	{
		add => Default.LocationChanged += value;
		remove => Default.LocationChanged -= value;
	}

	public static event EventHandler<GeolocationListeningFailedEventArgs>? ListeningFailed
	{
		add => Default.ListeningFailed += value;
		remove => Default.ListeningFailed -= value;
	}

	public static Task<Location?> GetLastKnownLocationAsync() => Default.GetLastKnownLocationAsync();

	public static Task<Location?> GetLocationAsync() => Default.GetLocationAsync();

	public static Task<Location?> GetLocationAsync(GeolocationRequest request, CancellationToken cancelToken = default)
		=> Default.GetLocationAsync(request, cancelToken);

	public static Task<bool> StartListeningForegroundAsync(GeolocationListeningRequest request) => Default.StartListeningForegroundAsync(request);

	public static void StopListeningForeground() => Default.StopListeningForeground();
}

sealed class GeolocationImplementation : IGeolocation
{
	// GeolocationPositionError codes.
	const int PermissionDenied = 1;

	Location? _last;
	int _watchId;

	public bool IsEnabled => BrowserJs.Has(BrowserJs.Global("navigator"), "geolocation");

	public bool IsListeningForeground { get; private set; }

	public event EventHandler<GeolocationLocationChangedEventArgs>? LocationChanged;

	public event EventHandler<GeolocationListeningFailedEventArgs>? ListeningFailed;

	public Task<Location?> GetLastKnownLocationAsync() => Task.FromResult(_last);

	public async Task<Location?> GetLocationAsync(GeolocationRequest request, CancellationToken cancelToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);
		EnsureEnabled();
		await EssentialsJs.EnsureLoadedAsync();

		var timeout = request.Timeout > TimeSpan.Zero ? request.Timeout.TotalMilliseconds : 0;
		var position = await EssentialsJs.GetLocation(HighAccuracy(request.DesiredAccuracy), timeout).WaitAsync(cancelToken);
		var error = position.GetPropertyAsInt32("error");
		if (error == PermissionDenied)
			throw new PermissionException("Location permission was denied.");
		if (error != 0)
			return null;

		return _last = ToLocation(position);
	}

	public async Task<bool> StartListeningForegroundAsync(GeolocationListeningRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);
		EnsureEnabled();
		if (IsListeningForeground)
			throw new InvalidOperationException("Already listening to location changes.");

		await EssentialsJs.EnsureLoadedAsync();
		IsListeningForeground = true;
		_watchId = EssentialsJs.WatchLocation(HighAccuracy(request.DesiredAccuracy), OnPosition);
		return true;
	}

	public void StopListeningForeground()
	{
		if (!IsListeningForeground)
			return;
		IsListeningForeground = false;
		EssentialsJs.ClearWatch(_watchId);
		_watchId = 0;
	}

	void OnPosition(JSObject position)
	{
		var error = position.GetPropertyAsInt32("error");
		if (error != 0)
		{
			// Timeouts and transient unavailability keep the watch alive; denial ends it.
			if (error == PermissionDenied)
			{
				StopListeningForeground();
				ListeningFailed?.Invoke(this, new GeolocationListeningFailedEventArgs(GeolocationError.Unauthorized));
			}
			return;
		}

		_last = ToLocation(position);
		LocationChanged?.Invoke(this, new GeolocationLocationChangedEventArgs(_last));
	}

	void EnsureEnabled()
	{
		if (!IsEnabled)
			throw new FeatureNotSupportedException("This browser does not support geolocation.");
	}

	static bool HighAccuracy(GeolocationAccuracy accuracy) => accuracy >= GeolocationAccuracy.High;

	static Location ToLocation(JSObject p)
	{
		static double? Optional(JSObject p, string name)
		{
			var value = p.GetPropertyAsDouble(name);
			return double.IsNaN(value) ? null : value;
		}

		return new Location(p.GetPropertyAsDouble("latitude"), p.GetPropertyAsDouble("longitude"),
			DateTimeOffset.FromUnixTimeMilliseconds((long)p.GetPropertyAsDouble("timestamp")))
		{
			Altitude = Optional(p, "altitude"),
			Accuracy = Optional(p, "accuracy"),
			VerticalAccuracy = Optional(p, "altitudeAccuracy"),
			Course = Optional(p, "heading"),
			Speed = Optional(p, "speed"),
		};
	}
}
