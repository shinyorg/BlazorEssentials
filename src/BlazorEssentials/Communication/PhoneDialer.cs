using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>Dials through tel:, which desktop browsers hand to a calling app if one is registered.</summary>
public interface IPhoneDialer
{
	bool IsSupported { get; }

	void Open(string number);
}

/// <summary>Static access to <see cref="IPhoneDialer"/>.</summary>
public static class PhoneDialer
{
	static IPhoneDialer? _default;

	public static IPhoneDialer Default => _default ??= new PhoneDialerImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static void Open(string number) => Default.Open(number);
}

sealed class PhoneDialerImplementation : IPhoneDialer
{
	public bool IsSupported => true;

	public void Open(string number)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(number);
		var digits = new string(number.Where(c => char.IsDigit(c) || c is '+' or '*' or '#').ToArray());
		EssentialsJs.WhenLoaded(() => EssentialsJs.Navigate("tel:" + Uri.EscapeDataString(digits)));
	}
}
