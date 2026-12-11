using System.Reflection;
using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum AppTheme
{
	Unspecified,
	Light,
	Dark,
}

public enum LayoutDirection
{
	Unknown,
	LeftToRight,
	RightToLeft,
}

/// <summary>Information about the running app.</summary>
public interface IAppInfo
{
	/// <summary>The app's identifier: the entry assembly name.</summary>
	string PackageName { get; }

	/// <summary>The app's display name: the entry assembly's title or product, falling back to its name.</summary>
	string Name { get; }

	/// <summary>The display version: the entry assembly's informational version, without any +commit suffix.</summary>
	string VersionString { get; }

	Version Version { get; }

	/// <summary>The build number: the entry assembly version's build component.</summary>
	string BuildString { get; }

	/// <summary>The theme the user's system prefers (prefers-color-scheme).</summary>
	AppTheme RequestedTheme { get; }

	/// <summary>The document's text direction (the dir attribute on &lt;html&gt; or &lt;body&gt;).</summary>
	LayoutDirection RequestedLayoutDirection { get; }
}

/// <summary>Static access to <see cref="IAppInfo"/>.</summary>
public static class AppInfo
{
	static IAppInfo? _default;

	public static IAppInfo Default => _default ??= new AppInfoImplementation();

	public static string PackageName => Default.PackageName;

	public static string Name => Default.Name;

	public static string VersionString => Default.VersionString;

	public static Version Version => Default.Version;

	public static string BuildString => Default.BuildString;

	public static AppTheme RequestedTheme => Default.RequestedTheme;

	public static LayoutDirection RequestedLayoutDirection => Default.RequestedLayoutDirection;
}

sealed class AppInfoImplementation : IAppInfo
{
	readonly Assembly _assembly = Assembly.GetEntryAssembly() ?? typeof(AppInfoImplementation).Assembly;

	public string PackageName => _assembly.GetName().Name ?? "app";

	public string Name => NonEmpty(_assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title)
		?? NonEmpty(_assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product)
		?? _assembly.GetName().Name
		?? "App";

	public string VersionString => NonEmpty(_assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0])
		?? Version.ToString();

	public Version Version => _assembly.GetName().Version ?? new Version(1, 0);

	public string BuildString => Version.Build < 0 ? "0" : Version.Build.ToString();

	public AppTheme RequestedTheme
		=> BrowserJs.MatchMedia("(prefers-color-scheme: dark)") ? AppTheme.Dark
		: BrowserJs.MatchMedia("(prefers-color-scheme: light)") ? AppTheme.Light
		: AppTheme.Unspecified;

	public LayoutDirection RequestedLayoutDirection
	{
		get
		{
			var document = BrowserJs.Global("document");
			var dir = Direction(document?.GetPropertyAsJSObject("body")) ?? Direction(document?.GetPropertyAsJSObject("documentElement"));
			return dir == "rtl" ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight;
		}
	}

	static string? Direction(System.Runtime.InteropServices.JavaScript.JSObject? element)
		=> NonEmpty(element?.GetPropertyAsString("dir"));

	static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
