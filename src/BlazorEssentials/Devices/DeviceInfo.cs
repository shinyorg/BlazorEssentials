using System.Text.RegularExpressions;
using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum DeviceIdiom
{
	Unknown,
	Phone,
	Tablet,
	Desktop,
}

/// <summary>
/// Device information from the user agent. Browsers do not expose hardware identity, so <see cref="Model"/> is the
/// browser, <see cref="Name"/> is the operating system and <see cref="Version"/> is the OS version.
/// </summary>
public interface IDeviceInfo
{
	/// <summary>The browser and its major version, such as "Chrome 142".</summary>
	string Model { get; }

	/// <summary>navigator.vendor, or "Unknown".</summary>
	string Manufacturer { get; }

	/// <summary>The operating system: iOS, Android, Windows, macOS, ChromeOS, Linux or Unknown.</summary>
	string Name { get; }

	string VersionString { get; }

	Version Version { get; }

	/// <summary>Desktop for a fine pointer; otherwise Phone or Tablet by the screen's short side.</summary>
	DeviceIdiom Idiom { get; }
}

/// <summary>Static access to <see cref="IDeviceInfo"/>.</summary>
public static class DeviceInfo
{
	static IDeviceInfo? _default;

	public static IDeviceInfo Default => _default ??= new DeviceInfoImplementation();

	public static string Model => Default.Model;

	public static string Manufacturer => Default.Manufacturer;

	public static string Name => Default.Name;

	public static string VersionString => Default.VersionString;

	public static Version Version => Default.Version;

	public static DeviceIdiom Idiom => Default.Idiom;
}

sealed partial class DeviceInfoImplementation : IDeviceInfo
{
	readonly Lazy<(string Os, string OsVersion, string Browser)> _agent = new(ParseUserAgent);

	public string Model => _agent.Value.Browser;

	public string Manufacturer => BrowserJs.NavigatorString("vendor") is { Length: > 0 } vendor ? vendor : "Unknown";

	public string Name => _agent.Value.Os;

	public string VersionString => _agent.Value.OsVersion;

	public Version Version => Version.TryParse(VersionString, out var v) ? v
		: int.TryParse(VersionString, out var major) ? new Version(major, 0) : new Version(0, 0);

	public DeviceIdiom Idiom
	{
		get
		{
			if (!BrowserJs.MatchMedia("(pointer: coarse)"))
				return DeviceIdiom.Desktop;
			var screen = BrowserJs.Global("screen");
			var shortSide = Math.Min(BrowserJs.Number(screen, "width", 0), BrowserJs.Number(screen, "height", 0));
			return shortSide >= 600 ? DeviceIdiom.Tablet : DeviceIdiom.Phone;
		}
	}

	static (string, string, string) ParseUserAgent()
	{
		var ua = BrowserJs.NavigatorString("userAgent") ?? string.Empty;

		var (os, version) = ua switch
		{
			_ when Match(Patterns.Iphone(), ua) is { } v => ("iOS", v),
			_ when Match(Patterns.Android(), ua) is { } v => ("Android", v),
			_ when Match(Patterns.Windows(), ua) is { } v => ("Windows", v),
			_ when Match(Patterns.Mac(), ua) is { } v => ("macOS", v),
			_ when ua.Contains("CrOS", StringComparison.Ordinal) => ("ChromeOS", ""),
			_ when ua.Contains("Linux", StringComparison.Ordinal) => ("Linux", ""),
			_ => ("Unknown", ""),
		};

		var browser = Match(Patterns.Edge(), ua) is { } edge ? $"Edge {edge}"
			: Match(Patterns.Firefox(), ua) is { } firefox ? $"Firefox {firefox}"
			: Match(Patterns.Chrome(), ua) is { } chrome ? $"Chrome {chrome}"
			: Match(Patterns.Safari(), ua) is { } safari ? $"Safari {safari}"
			: "Browser";

		return (os, version.Replace('_', '.'), browser);
	}

	static string? Match(Regex regex, string input) => regex.Match(input) is { Success: true } m ? m.Groups[1].Value : null;

	static partial class Patterns
	{
		[GeneratedRegex(@"(?:iPhone|iPad|iPod).*? OS (\d+(?:_\d+)*)")]
		public static partial Regex Iphone();

		[GeneratedRegex(@"Android (\d+(?:\.\d+)*)")]
		public static partial Regex Android();

		[GeneratedRegex(@"Windows NT (\d+\.\d+)")]
		public static partial Regex Windows();

		[GeneratedRegex(@"Mac OS X (\d+(?:[_.]\d+)*)")]
		public static partial Regex Mac();

		[GeneratedRegex(@"Edg/(\d+)")]
		public static partial Regex Edge();

		[GeneratedRegex(@"Firefox/(\d+)")]
		public static partial Regex Firefox();

		[GeneratedRegex(@"Chrome/(\d+)")]
		public static partial Regex Chrome();

		[GeneratedRegex(@"Version/(\d+(?:\.\d+)?).*Safari")]
		public static partial Regex Safari();
	}
}
