using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>navigator.vibrate (Android browsers; not Safari or desktop).</summary>
public interface IVibration
{
	bool IsSupported { get; }

	/// <summary>Vibrates for half a second.</summary>
	void Vibrate();

	/// <summary>Vibrates for <paramref name="duration"/>, clamped to 1-5000 ms.</summary>
	void Vibrate(TimeSpan duration);

	void Cancel();
}

/// <summary>Static access to <see cref="IVibration"/>.</summary>
public static class Vibration
{
	static IVibration? _default;

	public static IVibration Default => _default ??= new VibrationImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static void Vibrate() => Default.Vibrate();

	public static void Vibrate(TimeSpan duration) => Default.Vibrate(duration);

	public static void Cancel() => Default.Cancel();
}

sealed class VibrationImplementation : IVibration
{
	public bool IsSupported => BrowserJs.Has(BrowserJs.Global("navigator"), "vibrate");

	public void Vibrate() => Vibrate(TimeSpan.FromMilliseconds(500));

	public void Vibrate(TimeSpan duration)
	{
		if (!IsSupported)
			throw new FeatureNotSupportedException("This browser does not support vibration.");
		var ms = (int)Math.Clamp(duration.TotalMilliseconds, 1, 5000);
		EssentialsJs.WhenLoaded(() => EssentialsJs.Vibrate(ms));
	}

	public void Cancel()
	{
		if (IsSupported)
			EssentialsJs.WhenLoaded(() => EssentialsJs.Vibrate(0));
	}
}

public enum HapticFeedbackType
{
	Click,
	LongPress,
}

/// <summary>Short vibrations through navigator.vibrate.</summary>
public interface IHapticFeedback
{
	bool IsSupported { get; }

	void Perform(HapticFeedbackType type);
}

/// <summary>Static access to <see cref="IHapticFeedback"/>.</summary>
public static class HapticFeedback
{
	static IHapticFeedback? _default;

	public static IHapticFeedback Default => _default ??= new HapticFeedbackImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static void Perform(HapticFeedbackType type) => Default.Perform(type);
}

sealed class HapticFeedbackImplementation : IHapticFeedback
{
	public bool IsSupported => BrowserJs.Has(BrowserJs.Global("navigator"), "vibrate");

	public void Perform(HapticFeedbackType type)
	{
		if (!IsSupported)
			throw new FeatureNotSupportedException("This browser does not support haptic feedback.");
		var ms = type == HapticFeedbackType.LongPress ? 50 : 10;
		EssentialsJs.WhenLoaded(() => EssentialsJs.Vibrate(ms));
	}
}
