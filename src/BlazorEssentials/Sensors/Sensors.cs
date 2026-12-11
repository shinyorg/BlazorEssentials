using System.Numerics;
using System.Runtime.InteropServices.JavaScript;
using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum SensorSpeed
{
	/// <summary>About 5 readings a second.</summary>
	Default,

	/// <summary>About 16 readings a second.</summary>
	UI,

	/// <summary>About 50 readings a second.</summary>
	Game,

	/// <summary>Every reading the browser delivers.</summary>
	Fastest,
}

/// <summary>
/// A motion sensor. Desktop browsers often define the sensor APIs with no hardware behind them; where the browser says so
/// (Chromium does), <see cref="IsSupported"/> is false and a running sensor stops itself. Where it cannot tell yet (iOS
/// before the permission prompt, desktop Safari), <see cref="IsSupported"/> is true and readings may never arrive.
/// On iOS, <see cref="Start"/> must be called from a user gesture so the motion permission prompt can appear.
/// </summary>
public interface ISensor
{
	bool IsSupported { get; }

	bool IsMonitoring { get; }

	void Start(SensorSpeed sensorSpeed);

	void Stop();
}

/// <param name="Acceleration">In G (1 = 9.80665 m/s²), gravity included.</param>
public readonly record struct AccelerometerData(Vector3 Acceleration)
{
	public AccelerometerData(double x, double y, double z) : this(new Vector3((float)x, (float)y, (float)z)) { }
}

/// <param name="AngularVelocity">In radians per second.</param>
public readonly record struct GyroscopeData(Vector3 AngularVelocity)
{
	public GyroscopeData(double x, double y, double z) : this(new Vector3((float)x, (float)y, (float)z)) { }
}

/// <param name="MagneticField">In microteslas.</param>
public readonly record struct MagnetometerData(Vector3 MagneticField)
{
	public MagnetometerData(double x, double y, double z) : this(new Vector3((float)x, (float)y, (float)z)) { }
}

public readonly record struct OrientationSensorData(Quaternion Orientation)
{
	public OrientationSensorData(double x, double y, double z, double w) : this(new Quaternion((float)x, (float)y, (float)z, (float)w)) { }
}

/// <param name="HeadingMagneticNorth">Degrees clockwise from magnetic north.</param>
public readonly record struct CompassData(double HeadingMagneticNorth);

public class AccelerometerChangedEventArgs(AccelerometerData reading) : EventArgs
{
	public AccelerometerData Reading { get; } = reading;
}

public class GyroscopeChangedEventArgs(GyroscopeData reading) : EventArgs
{
	public GyroscopeData Reading { get; } = reading;
}

public class MagnetometerChangedEventArgs(MagnetometerData reading) : EventArgs
{
	public MagnetometerData Reading { get; } = reading;
}

public class OrientationSensorChangedEventArgs(OrientationSensorData reading) : EventArgs
{
	public OrientationSensorData Reading { get; } = reading;
}

public class CompassChangedEventArgs(CompassData reading) : EventArgs
{
	public CompassData Reading { get; } = reading;
}

/// <summary>devicemotion: acceleration including gravity.</summary>
public interface IAccelerometer : ISensor
{
	event EventHandler<AccelerometerChangedEventArgs>? ReadingChanged;

	/// <summary>Raised when total acceleration passes 2.5 G, at most twice a second.</summary>
	event EventHandler? ShakeDetected;
}

/// <summary>devicemotion: rotation rate.</summary>
public interface IGyroscope : ISensor
{
	event EventHandler<GyroscopeChangedEventArgs>? ReadingChanged;
}

/// <summary>Generic Sensor API Magnetometer (Chromium, behind a flag on most platforms).</summary>
public interface IMagnetometer : ISensor
{
	event EventHandler<MagnetometerChangedEventArgs>? ReadingChanged;
}

/// <summary>deviceorientation, as a quaternion.</summary>
public interface IOrientationSensor : ISensor
{
	event EventHandler<OrientationSensorChangedEventArgs>? ReadingChanged;
}

/// <summary>deviceorientationabsolute (Chromium) or webkitCompassHeading (Safari).</summary>
public interface ICompass : ISensor
{
	event EventHandler<CompassChangedEventArgs>? ReadingChanged;

	/// <summary>Starts, optionally smoothing the heading with a low-pass filter.</summary>
	void Start(SensorSpeed sensorSpeed, bool applyLowPassFilter);
}

/// <summary>Static access to <see cref="IAccelerometer"/>.</summary>
public static class Accelerometer
{
	static IAccelerometer? _default;

	public static IAccelerometer Default => _default ??= new AccelerometerImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static bool IsMonitoring => Default.IsMonitoring;

	public static void Start(SensorSpeed sensorSpeed) => Default.Start(sensorSpeed);

	public static void Stop() => Default.Stop();

	public static event EventHandler<AccelerometerChangedEventArgs>? ReadingChanged
	{
		add => Default.ReadingChanged += value;
		remove => Default.ReadingChanged -= value;
	}

	public static event EventHandler? ShakeDetected
	{
		add => Default.ShakeDetected += value;
		remove => Default.ShakeDetected -= value;
	}
}

/// <summary>Static access to <see cref="IGyroscope"/>.</summary>
public static class Gyroscope
{
	static IGyroscope? _default;

	public static IGyroscope Default => _default ??= new GyroscopeImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static bool IsMonitoring => Default.IsMonitoring;

	public static void Start(SensorSpeed sensorSpeed) => Default.Start(sensorSpeed);

	public static void Stop() => Default.Stop();

	public static event EventHandler<GyroscopeChangedEventArgs>? ReadingChanged
	{
		add => Default.ReadingChanged += value;
		remove => Default.ReadingChanged -= value;
	}
}

/// <summary>Static access to <see cref="IMagnetometer"/>.</summary>
public static class Magnetometer
{
	static IMagnetometer? _default;

	public static IMagnetometer Default => _default ??= new MagnetometerImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static bool IsMonitoring => Default.IsMonitoring;

	public static void Start(SensorSpeed sensorSpeed) => Default.Start(sensorSpeed);

	public static void Stop() => Default.Stop();

	public static event EventHandler<MagnetometerChangedEventArgs>? ReadingChanged
	{
		add => Default.ReadingChanged += value;
		remove => Default.ReadingChanged -= value;
	}
}

/// <summary>Static access to <see cref="IOrientationSensor"/>.</summary>
public static class OrientationSensor
{
	static IOrientationSensor? _default;

	public static IOrientationSensor Default => _default ??= new OrientationSensorImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static bool IsMonitoring => Default.IsMonitoring;

	public static void Start(SensorSpeed sensorSpeed) => Default.Start(sensorSpeed);

	public static void Stop() => Default.Stop();

	public static event EventHandler<OrientationSensorChangedEventArgs>? ReadingChanged
	{
		add => Default.ReadingChanged += value;
		remove => Default.ReadingChanged -= value;
	}
}

/// <summary>Static access to <see cref="ICompass"/>.</summary>
public static class Compass
{
	static ICompass? _default;

	public static ICompass Default => _default ??= new CompassImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static bool IsMonitoring => Default.IsMonitoring;

	public static void Start(SensorSpeed sensorSpeed) => Default.Start(sensorSpeed);

	public static void Start(SensorSpeed sensorSpeed, bool applyLowPassFilter) => Default.Start(sensorSpeed, applyLowPassFilter);

	public static void Stop() => Default.Stop();

	public static event EventHandler<CompassChangedEventArgs>? ReadingChanged
	{
		add => Default.ReadingChanged += value;
		remove => Default.ReadingChanged -= value;
	}
}

/// <summary>Shared start/stop plumbing for sensors backed by DeviceMotion/DeviceOrientation events or the Generic Sensor API.</summary>
abstract class SensorImplementation(string kind, string supportGlobal) : ISensor
{
	int _id;
	int _generation;

	public bool IsMonitoring { get; private set; }

	// Before the module loads only the API's presence is known; afterwards its hardware probe also rules out desktop
	// browsers that define the API without a sensor behind it.
	public bool IsSupported => EssentialsJs.IsLoaded
		? EssentialsJs.SensorSupported(kind)
		: JSHost.GlobalThis.HasProperty(supportGlobal);

	public void Start(SensorSpeed sensorSpeed)
	{
		if (!IsSupported)
			throw new FeatureNotSupportedException($"The {kind} sensor is not available in this browser.");
		if (IsMonitoring)
			throw new InvalidOperationException($"The {kind} sensor is already being monitored.");

		IsMonitoring = true;
		var generation = ++_generation;
		var interval = sensorSpeed switch
		{
			SensorSpeed.Fastest => 0,
			SensorSpeed.Game => 20,
			SensorSpeed.UI => 60,
			_ => 200,
		};
		StartAsync(generation, interval);
	}

	async void StartAsync(int generation, double interval)
	{
		try
		{
			await EssentialsJs.EnsureLoadedAsync();
			var id = await EssentialsJs.StartSensor(kind, interval, reading =>
			{
				if (reading.HasProperty("unavailable"))
					OnUnavailable(generation);
				else
					OnReading(
						reading.GetPropertyAsDouble("x"), reading.GetPropertyAsDouble("y"),
						reading.GetPropertyAsDouble("z"), reading.GetPropertyAsDouble("w"));
			});

			// Stop() ran (or a new Start began) while the permission prompt was open.
			if (generation != _generation)
			{
				if (id != 0)
					EssentialsJs.StopSensor(id);
				return;
			}
			_id = id;
			if (id == 0)
				IsMonitoring = false;
		}
		catch (Exception ex)
		{
			IsMonitoring = false;
			Console.Error.WriteLine($"[blazor-essentials] {kind} failed to start: {ex.Message}");
		}
	}

	// The browser revealed there is no hardware behind the API, so no readings will ever arrive.
	void OnUnavailable(int generation)
	{
		if (generation != _generation)
			return;
		Stop();
		Console.Error.WriteLine($"[blazor-essentials] {kind}: this device has no {kind} sensor; monitoring stopped.");
	}

	public void Stop()
	{
		if (!IsMonitoring)
			return;
		IsMonitoring = false;
		_generation++;
		if (_id != 0)
			EssentialsJs.StopSensor(_id);
		_id = 0;
	}

	protected abstract void OnReading(double x, double y, double z, double w);
}

sealed class AccelerometerImplementation() : SensorImplementation("accelerometer", "DeviceMotionEvent"), IAccelerometer
{
	// Shake: total acceleration well beyond gravity, debounced.
	const double ShakeThresholdG = 2.5;
	DateTime _lastShake;

	public event EventHandler<AccelerometerChangedEventArgs>? ReadingChanged;

	public event EventHandler? ShakeDetected;

	protected override void OnReading(double x, double y, double z, double w)
	{
		ReadingChanged?.Invoke(this, new AccelerometerChangedEventArgs(new AccelerometerData(x, y, z)));
		if (Math.Sqrt(x * x + y * y + z * z) > ShakeThresholdG && DateTime.UtcNow - _lastShake > TimeSpan.FromMilliseconds(500))
		{
			_lastShake = DateTime.UtcNow;
			ShakeDetected?.Invoke(this, EventArgs.Empty);
		}
	}
}

sealed class GyroscopeImplementation() : SensorImplementation("gyroscope", "DeviceMotionEvent"), IGyroscope
{
	public event EventHandler<GyroscopeChangedEventArgs>? ReadingChanged;

	protected override void OnReading(double x, double y, double z, double w)
		=> ReadingChanged?.Invoke(this, new GyroscopeChangedEventArgs(new GyroscopeData(x, y, z)));
}

sealed class MagnetometerImplementation() : SensorImplementation("magnetometer", "Magnetometer"), IMagnetometer
{
	public event EventHandler<MagnetometerChangedEventArgs>? ReadingChanged;

	protected override void OnReading(double x, double y, double z, double w)
		=> ReadingChanged?.Invoke(this, new MagnetometerChangedEventArgs(new MagnetometerData(x, y, z)));
}

sealed class OrientationSensorImplementation() : SensorImplementation("orientation", "DeviceOrientationEvent"), IOrientationSensor
{
	public event EventHandler<OrientationSensorChangedEventArgs>? ReadingChanged;

	protected override void OnReading(double x, double y, double z, double w)
		=> ReadingChanged?.Invoke(this, new OrientationSensorChangedEventArgs(new OrientationSensorData(x, y, z, w)));
}

sealed class CompassImplementation() : SensorImplementation("compass", "DeviceOrientationEvent"), ICompass
{
	const double Alpha = 0.25;
	bool _lowPass;
	double? _filtered;

	public event EventHandler<CompassChangedEventArgs>? ReadingChanged;

	public void Start(SensorSpeed sensorSpeed, bool applyLowPassFilter)
	{
		_lowPass = applyLowPassFilter;
		_filtered = null;
		Start(sensorSpeed);
	}

	protected override void OnReading(double x, double y, double z, double w)
	{
		var heading = x;
		if (_lowPass)
		{
			// Filter on the circle so 359° → 1° does not swing through 180°.
			if (_filtered is { } previous)
			{
				var delta = ((heading - previous + 540) % 360) - 180;
				heading = (previous + Alpha * delta + 360) % 360;
			}
			_filtered = heading;
		}
		ReadingChanged?.Invoke(this, new CompassChangedEventArgs(new CompassData(heading)));
	}
}
