namespace BlazorEssentials;

/// <summary>Tracks the app versions and builds this browser has run, kept in <see cref="IPreferences"/>.</summary>
public interface IVersionTracking
{
	/// <summary>Records the current version and build. Reading any other member does the same.</summary>
	void Track();

	bool IsFirstLaunchEver { get; }

	bool IsFirstLaunchForCurrentVersion { get; }

	bool IsFirstLaunchForCurrentBuild { get; }

	string CurrentVersion { get; }

	string CurrentBuild { get; }

	string? PreviousVersion { get; }

	string? PreviousBuild { get; }

	string? FirstInstalledVersion { get; }

	string? FirstInstalledBuild { get; }

	IReadOnlyList<string> VersionHistory { get; }

	IReadOnlyList<string> BuildHistory { get; }

	bool IsFirstLaunchForVersion(string version);

	bool IsFirstLaunchForBuild(string build);
}

/// <summary>Static access to <see cref="IVersionTracking"/>.</summary>
public static class VersionTracking
{
	static IVersionTracking? _default;

	public static IVersionTracking Default => _default ??= new VersionTrackingImplementation(Preferences.Default, AppInfo.Default);

	public static void Track() => Default.Track();

	public static bool IsFirstLaunchEver => Default.IsFirstLaunchEver;

	public static bool IsFirstLaunchForCurrentVersion => Default.IsFirstLaunchForCurrentVersion;

	public static bool IsFirstLaunchForCurrentBuild => Default.IsFirstLaunchForCurrentBuild;

	public static string CurrentVersion => Default.CurrentVersion;

	public static string CurrentBuild => Default.CurrentBuild;

	public static string? PreviousVersion => Default.PreviousVersion;

	public static string? PreviousBuild => Default.PreviousBuild;

	public static string? FirstInstalledVersion => Default.FirstInstalledVersion;

	public static string? FirstInstalledBuild => Default.FirstInstalledBuild;

	public static IReadOnlyList<string> VersionHistory => Default.VersionHistory;

	public static IReadOnlyList<string> BuildHistory => Default.BuildHistory;

	public static bool IsFirstLaunchForVersion(string version) => Default.IsFirstLaunchForVersion(version);

	public static bool IsFirstLaunchForBuild(string build) => Default.IsFirstLaunchForBuild(build);
}

/// <summary>
/// Version history kept in Preferences. Nothing is read or written until first use, so resolving the service does
/// not consume first-launch state.
/// </summary>
sealed class VersionTrackingImplementation(IPreferences preferences, IAppInfo appInfo) : IVersionTracking
{
	const string SharedName = "BlazorEssentials.VersionTracking";
	const string VersionsKey = "VersionTracking.Versions";
	const string BuildsKey = "VersionTracking.Builds";

	State? _state;

	sealed record State(bool FirstEver, bool FirstForVersion, bool FirstForBuild, List<string> Versions, List<string> Builds);

	State Current => _state ??= Load();

	State Load()
	{
		var firstEver = !preferences.ContainsKey(VersionsKey, SharedName) || !preferences.ContainsKey(BuildsKey, SharedName);
		var versions = firstEver ? new List<string>() : Read(VersionsKey);
		var builds = firstEver ? new List<string>() : Read(BuildsKey);

		var firstForVersion = !versions.Contains(CurrentVersion);
		if (firstForVersion)
			versions.Add(CurrentVersion);
		var firstForBuild = !builds.Contains(CurrentBuild);
		if (firstForBuild)
			builds.Add(CurrentBuild);

		preferences.Set(VersionsKey, string.Join('|', versions), SharedName);
		preferences.Set(BuildsKey, string.Join('|', builds), SharedName);
		return new State(firstEver, firstForVersion, firstForBuild, versions, builds);
	}

	List<string> Read(string key)
		=> preferences.Get(key, string.Empty, SharedName).Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();

	public void Track() => _ = Current;

	public bool IsFirstLaunchEver => Current.FirstEver;

	public bool IsFirstLaunchForCurrentVersion => Current.FirstForVersion;

	public bool IsFirstLaunchForCurrentBuild => Current.FirstForBuild;

	public string CurrentVersion => appInfo.VersionString;

	public string CurrentBuild => appInfo.BuildString;

	public string? PreviousVersion => Previous(Current.Versions);

	public string? PreviousBuild => Previous(Current.Builds);

	public string? FirstInstalledVersion => Current.Versions.FirstOrDefault();

	public string? FirstInstalledBuild => Current.Builds.FirstOrDefault();

	public IReadOnlyList<string> VersionHistory => Current.Versions.ToArray();

	public IReadOnlyList<string> BuildHistory => Current.Builds.ToArray();

	public bool IsFirstLaunchForVersion(string version) => CurrentVersion == version && IsFirstLaunchForCurrentVersion;

	public bool IsFirstLaunchForBuild(string build) => CurrentBuild == build && IsFirstLaunchForCurrentBuild;

	static string? Previous(List<string> history) => history.Count >= 2 ? history[^2] : null;
}
