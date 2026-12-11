using System.Globalization;
using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>Simple key/value settings that survive page reloads.</summary>
public interface IPreferences
{
	bool ContainsKey(string key, string? sharedName = null);

	void Remove(string key, string? sharedName = null);

	void Clear(string? sharedName = null);

	/// <summary>Stores a string, bool, integer, floating point, decimal, <see cref="DateTime"/> or <see cref="DateTimeOffset"/>. A null value removes the key.</summary>
	void Set<T>(string key, T value, string? sharedName = null);

	T Get<T>(string key, T defaultValue, string? sharedName = null);
}

/// <summary>Static access to <see cref="IPreferences"/>.</summary>
public static class Preferences
{
	static IPreferences? _default;

	public static IPreferences Default => _default ??= new PreferencesImplementation();

	public static bool ContainsKey(string key, string? sharedName = null) => Default.ContainsKey(key, sharedName);

	public static void Remove(string key, string? sharedName = null) => Default.Remove(key, sharedName);

	public static void Clear(string? sharedName = null) => Default.Clear(sharedName);

	public static void Set<T>(string key, T value, string? sharedName = null) => Default.Set(key, value, sharedName);

	public static T Get<T>(string key, T defaultValue, string? sharedName = null) => Default.Get(key, defaultValue, sharedName);
}

/// <summary>
/// Preferences in localStorage. Keys are namespaced by shared name ("essentials:{sharedName}:{key}") and values are
/// stored with invariant formatting; DateTime round-trips through ToBinary so Kind is preserved.
/// </summary>
sealed class PreferencesImplementation : IPreferences
{
	const string DefaultSharedName = "default";

	public bool ContainsKey(string key, string? sharedName = null) => BrowserJs.StorageGet(Key(key, sharedName)) is not null;

	public void Remove(string key, string? sharedName = null) => BrowserJs.StorageRemove(Key(key, sharedName));

	public void Clear(string? sharedName = null)
	{
		var prefix = Prefix(sharedName);
		var keys = Enumerable.Range(0, BrowserJs.StorageLength)
			.Select(BrowserJs.StorageKey)
			.OfType<string>()
			.Where(k => k.StartsWith(prefix, StringComparison.Ordinal))
			.ToList();
		foreach (var k in keys)
			BrowserJs.StorageRemove(k);
	}

	public void Set<T>(string key, T value, string? sharedName = null)
	{
		if (value is null)
		{
			Remove(key, sharedName);
			return;
		}

		var text = value switch
		{
			string s => s,
			bool b => b ? "true" : "false",
			int or long or short or byte => Convert.ToString(value, CultureInfo.InvariantCulture)!,
			double d => d.ToString("R", CultureInfo.InvariantCulture),
			float f => f.ToString("R", CultureInfo.InvariantCulture),
			decimal m => m.ToString(CultureInfo.InvariantCulture),
			DateTime dt => dt.ToBinary().ToString(CultureInfo.InvariantCulture),
			DateTimeOffset dto => dto.ToString("O", CultureInfo.InvariantCulture),
			_ => throw new NotSupportedException($"Value type '{typeof(T)}' is not supported by Preferences."),
		};
		BrowserJs.StorageSet(Key(key, sharedName), text);
	}

	public T Get<T>(string key, T defaultValue, string? sharedName = null)
	{
		var text = BrowserJs.StorageGet(Key(key, sharedName));
		if (text is null)
			return defaultValue;

		try
		{
			object? value = defaultValue switch
			{
				string => text,
				bool => text == "true",
				int => int.Parse(text, CultureInfo.InvariantCulture),
				long => long.Parse(text, CultureInfo.InvariantCulture),
				short => short.Parse(text, CultureInfo.InvariantCulture),
				byte => byte.Parse(text, CultureInfo.InvariantCulture),
				double => double.Parse(text, CultureInfo.InvariantCulture),
				float => float.Parse(text, CultureInfo.InvariantCulture),
				decimal => decimal.Parse(text, CultureInfo.InvariantCulture),
				DateTime => DateTime.FromBinary(long.Parse(text, CultureInfo.InvariantCulture)),
				DateTimeOffset => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
				// A null default (string? or Nullable<T>) gives no runtime type; fall back to T.
				_ when typeof(T) == typeof(string) => text,
				_ => null,
			};
			return value is T typed ? typed : defaultValue;
		}
		catch (FormatException)
		{
			return defaultValue;
		}
		catch (OverflowException)
		{
			return defaultValue;
		}
	}

	static string Prefix(string? sharedName) => $"essentials:{(string.IsNullOrEmpty(sharedName) ? DefaultSharedName : sharedName)}:";

	static string Key(string key, string? sharedName)
	{
		ArgumentNullException.ThrowIfNull(key);
		return Prefix(sharedName) + key;
	}
}
