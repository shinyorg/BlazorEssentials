using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum BatteryState
{
	Unknown,
	Charging,
	Discharging,
	Full,
	NotCharging,
	NotPresent,
}

public enum BatteryPowerSource
{
	Unknown,
	Battery,
	AC,
	Usb,
	Wireless,
}

public class BatteryInfoChangedEventArgs(double chargeLevel, BatteryState state, BatteryPowerSource powerSource) : EventArgs
{
	public double ChargeLevel { get; } = chargeLevel;

	public BatteryState State { get; } = state;

	public BatteryPowerSource PowerSource { get; } = powerSource;
}

/// <summary>
/// Battery Status API (Chromium only). Until the async API answers, and where it is missing, the battery reads as full
/// with an unknown state rather than guessing.
/// </summary>
public interface IBattery
{
	/// <summary>0 to 1.</summary>
	double ChargeLevel { get; }

	BatteryState State { get; }

	BatteryPowerSource PowerSource { get; }

	event EventHandler<BatteryInfoChangedEventArgs> BatteryInfoChanged;
}

/// <summary>Static access to <see cref="IBattery"/>.</summary>
public static class Battery
{
	static IBattery? _default;

	public static IBattery Default => _default ??= new BatteryImplementation();

	public static double ChargeLevel => Default.ChargeLevel;

	public static BatteryState State => Default.State;

	public static BatteryPowerSource PowerSource => Default.PowerSource;

	public static event EventHandler<BatteryInfoChangedEventArgs> BatteryInfoChanged
	{
		add => Default.BatteryInfoChanged += value;
		remove => Default.BatteryInfoChanged -= value;
	}
}

sealed class BatteryImplementation : IBattery
{
	EventHandler<BatteryInfoChangedEventArgs>? _changed;
	bool _started;
	double _level = 1;
	BatteryState _state = BatteryState.Unknown;
	BatteryPowerSource _source = BatteryPowerSource.Unknown;

	// The browser's battery is read on first use, not when the app starts.
	public double ChargeLevel { get { EnsureStarted(); return _level; } }

	public BatteryState State { get { EnsureStarted(); return _state; } }

	public BatteryPowerSource PowerSource { get { EnsureStarted(); return _source; } }

	public event EventHandler<BatteryInfoChangedEventArgs> BatteryInfoChanged
	{
		add { EnsureStarted(); _changed += value; }
		remove => _changed -= value;
	}

	void EnsureStarted()
	{
		if (_started)
			return;
		_started = true;
		EssentialsJs.WhenLoaded(() => _ = EssentialsJs.StartBattery(OnBattery));
	}

	void OnBattery(double level, bool charging, double chargingTime)
	{
		_level = level;
		_state = charging ? (level >= 1 || chargingTime == 0 ? BatteryState.Full : BatteryState.Charging) : BatteryState.Discharging;
		_source = charging ? BatteryPowerSource.AC : BatteryPowerSource.Battery;
		_changed?.Invoke(this, new BatteryInfoChangedEventArgs(_level, _state, _source));
	}
}
