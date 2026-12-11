using System.Runtime.InteropServices.JavaScript;
using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum DisplayOrientation
{
	Unknown,
	Portrait,
	Landscape,
}

public enum DisplayRotation
{
	Unknown,
	Rotation0,
	Rotation90,
	Rotation180,
	Rotation270,
}

/// <summary>Screen metrics. <see cref="Width"/> and <see cref="Height"/> are physical pixels (CSS pixels × <see cref="Density"/>).</summary>
public readonly record struct DisplayInfo(
	double Width,
	double Height,
	double Density,
	DisplayOrientation Orientation,
	DisplayRotation Rotation,
	float RefreshRate);

public class DisplayInfoChangedEventArgs(DisplayInfo displayInfo) : EventArgs
{
	public DisplayInfo DisplayInfo { get; } = displayInfo;
}

/// <summary>The screen the page is on.</summary>
public interface IDeviceDisplay
{
	/// <summary>Keeps the screen awake through the Screen Wake Lock API; re-acquired when the tab becomes visible again.</summary>
	bool KeepScreenOn { get; set; }

	DisplayInfo MainDisplayInfo { get; }

	/// <summary>Raised on resize, orientation and pixel ratio (zoom, moving screens) changes.</summary>
	event EventHandler<DisplayInfoChangedEventArgs> MainDisplayInfoChanged;
}

/// <summary>Static access to <see cref="IDeviceDisplay"/>.</summary>
public static class DeviceDisplay
{
	static IDeviceDisplay? _default;

	public static IDeviceDisplay Default => _default ??= new DeviceDisplayImplementation();

	public static bool KeepScreenOn
	{
		get => Default.KeepScreenOn;
		set => Default.KeepScreenOn = value;
	}

	public static DisplayInfo MainDisplayInfo => Default.MainDisplayInfo;

	public static event EventHandler<DisplayInfoChangedEventArgs> MainDisplayInfoChanged
	{
		add => Default.MainDisplayInfoChanged += value;
		remove => Default.MainDisplayInfoChanged -= value;
	}
}

sealed class DeviceDisplayImplementation : IDeviceDisplay
{
	EventHandler<DisplayInfoChangedEventArgs>? _changed;
	bool _observing;
	bool _keepScreenOn;
	DisplayInfo? _last;

	public bool KeepScreenOn
	{
		get => _keepScreenOn;
		set
		{
			_keepScreenOn = value;
			EssentialsJs.WhenLoaded(() => EssentialsJs.SetKeepScreenOn(value));
		}
	}

	public DisplayInfo MainDisplayInfo
	{
		get
		{
			var screen = BrowserJs.Global("screen");
			var density = BrowserJs.Number(JSHost.GlobalThis, "devicePixelRatio", 1);
			var width = BrowserJs.Number(screen, "width", 0);
			var height = BrowserJs.Number(screen, "height", 0);

			var screenOrientation = BrowserJs.Has(screen, "orientation") ? screen!.GetPropertyAsJSObject("orientation") : null;
			var orientationType = screenOrientation?.GetPropertyAsString("type") ?? "";
			var angle = BrowserJs.Number(screenOrientation, "angle", 0);
			var orientation = orientationType.StartsWith("portrait", StringComparison.Ordinal) ? DisplayOrientation.Portrait
				: orientationType.StartsWith("landscape", StringComparison.Ordinal) ? DisplayOrientation.Landscape
				: width >= height ? DisplayOrientation.Landscape : DisplayOrientation.Portrait;
			var rotation = ((int)angle % 360) switch
			{
				90 => DisplayRotation.Rotation90,
				180 => DisplayRotation.Rotation180,
				270 => DisplayRotation.Rotation270,
				_ => DisplayRotation.Rotation0,
			};

			// Browsers do not report the refresh rate.
			return new DisplayInfo(width * density, height * density, density, orientation, rotation, 60f);
		}
	}

	public event EventHandler<DisplayInfoChangedEventArgs> MainDisplayInfoChanged
	{
		add
		{
			_changed += value;
			if (_observing)
				return;
			// The JS listener cannot be removed, so register once and filter on subscribers.
			_observing = true;
			_last = MainDisplayInfo;
			EssentialsJs.WhenLoaded(() => EssentialsJs.ObserveDisplay(OnDisplayChanged));
		}
		remove => _changed -= value;
	}

	void OnDisplayChanged()
	{
		if (_changed is null)
			return;
		var info = MainDisplayInfo;
		if (_last is { } last && last.Equals(info))
			return;
		_last = info;
		_changed.Invoke(this, new DisplayInfoChangedEventArgs(info));
	}
}
