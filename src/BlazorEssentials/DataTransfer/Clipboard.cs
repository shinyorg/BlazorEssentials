using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>
/// Async Clipboard API. Reading needs permission and page focus. <see cref="HasText"/> cannot query the clipboard
/// synchronously, so it reflects what this page last copied, read or saw being copied.
/// </summary>
public interface IClipboard
{
	bool HasText { get; }

	Task SetTextAsync(string? text);

	Task<string?> GetTextAsync();

	/// <summary>Raised when this page sets the clipboard, and for copies and cuts inside the document.</summary>
	event EventHandler<EventArgs> ClipboardContentChanged;
}

/// <summary>Static access to <see cref="IClipboard"/>.</summary>
public static class Clipboard
{
	static IClipboard? _default;

	public static IClipboard Default => _default ??= new ClipboardImplementation();

	public static bool HasText => Default.HasText;

	public static Task SetTextAsync(string? text) => Default.SetTextAsync(text);

	public static Task<string?> GetTextAsync() => Default.GetTextAsync();

	public static event EventHandler<EventArgs> ClipboardContentChanged
	{
		add => Default.ClipboardContentChanged += value;
		remove => Default.ClipboardContentChanged -= value;
	}
}

sealed class ClipboardImplementation : IClipboard
{
	EventHandler<EventArgs>? _changed;
	bool _observing;
	bool _hasText;

	public bool HasText => _hasText;

	public async Task SetTextAsync(string? text)
	{
		await BrowserJs.ClipboardWrite(text ?? string.Empty);
		_hasText = !string.IsNullOrEmpty(text);
		_changed?.Invoke(this, EventArgs.Empty);
	}

	public async Task<string?> GetTextAsync()
	{
		var text = await BrowserJs.ClipboardRead();
		_hasText = !string.IsNullOrEmpty(text);
		return text;
	}

	public event EventHandler<EventArgs> ClipboardContentChanged
	{
		add
		{
			_changed += value;
			if (_observing)
				return;
			_observing = true;
			// Only copies and cuts inside this document are observable.
			EssentialsJs.WhenLoaded(() => EssentialsJs.ObserveClipboard(() =>
			{
				_hasText = true;
				_changed?.Invoke(this, EventArgs.Empty);
			}));
		}
		remove => _changed -= value;
	}
}
