using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum NetworkAccess
{
	Unknown,
	None,
	Local,
	ConstrainedInternet,
	Internet,
}

public enum ConnectionProfile
{
	Unknown,
	Bluetooth,
	Cellular,
	Ethernet,
	WiFi,
}

public class ConnectivityChangedEventArgs(NetworkAccess access, IEnumerable<ConnectionProfile> connectionProfiles) : EventArgs
{
	public NetworkAccess NetworkAccess { get; } = access;

	public IEnumerable<ConnectionProfile> ConnectionProfiles { get; } = connectionProfiles;
}

/// <summary>
/// navigator.onLine plus the Network Information API where available. onLine only says a network is attached, not that
/// the internet is reachable, so "online" maps to <see cref="NetworkAccess.Internet"/>.
/// </summary>
public interface IConnectivity
{
	NetworkAccess NetworkAccess { get; }

	/// <summary>The connection type where the Network Information API reports it (Chromium on Android); otherwise Unknown.</summary>
	IEnumerable<ConnectionProfile> ConnectionProfiles { get; }

	event EventHandler<ConnectivityChangedEventArgs> ConnectivityChanged;
}

/// <summary>Static access to <see cref="IConnectivity"/>.</summary>
public static class Connectivity
{
	static IConnectivity? _default;

	public static IConnectivity Default => _default ??= new ConnectivityImplementation();

	public static NetworkAccess NetworkAccess => Default.NetworkAccess;

	public static IEnumerable<ConnectionProfile> ConnectionProfiles => Default.ConnectionProfiles;

	public static event EventHandler<ConnectivityChangedEventArgs> ConnectivityChanged
	{
		add => Default.ConnectivityChanged += value;
		remove => Default.ConnectivityChanged -= value;
	}
}

sealed class ConnectivityImplementation : IConnectivity
{
	EventHandler<ConnectivityChangedEventArgs>? _changed;
	bool _observing;
	NetworkAccess _lastAccess;
	ConnectionProfile[] _lastProfiles = [];

	public NetworkAccess NetworkAccess
		=> BrowserJs.Global("navigator")?.GetPropertyAsBoolean("onLine") == false ? NetworkAccess.None : NetworkAccess.Internet;

	public IEnumerable<ConnectionProfile> ConnectionProfiles
	{
		get
		{
			if (NetworkAccess == NetworkAccess.None)
				return [];
			// Without the module the type is unknown rather than wrong.
			var type = EssentialsJs.IsLoaded ? EssentialsJs.ConnectionType() : "";
			return [type switch
			{
				"wifi" => ConnectionProfile.WiFi,
				"ethernet" => ConnectionProfile.Ethernet,
				"cellular" => ConnectionProfile.Cellular,
				"bluetooth" => ConnectionProfile.Bluetooth,
				_ => ConnectionProfile.Unknown,
			}];
		}
	}

	public event EventHandler<ConnectivityChangedEventArgs> ConnectivityChanged
	{
		add
		{
			_changed += value;
			if (_observing)
				return;
			// Listeners stay registered for the page's lifetime; events are dropped while unsubscribed.
			_observing = true;
			_lastAccess = NetworkAccess;
			_lastProfiles = ConnectionProfiles.ToArray();
			EssentialsJs.WhenLoaded(() => EssentialsJs.ObserveConnectivity(OnChanged));
		}
		remove => _changed -= value;
	}

	void OnChanged()
	{
		var access = NetworkAccess;
		var profiles = ConnectionProfiles.ToArray();
		if (access == _lastAccess && profiles.SequenceEqual(_lastProfiles))
			return;
		_lastAccess = access;
		_lastProfiles = profiles;
		_changed?.Invoke(this, new ConnectivityChangedEventArgs(access, profiles));
	}
}
