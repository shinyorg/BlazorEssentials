using BlazorEssentials.Interop;

namespace BlazorEssentials;

public enum BrowserLaunchMode
{
	SystemPreferred,
	External,
}

/// <summary>Opens web pages.</summary>
public interface IBrowser
{
	/// <summary>Opens <paramref name="uri"/> in a new tab. There is no in-app browser, so every mode opens a tab.</summary>
	Task<bool> OpenAsync(Uri uri, BrowserLaunchMode launchMode = BrowserLaunchMode.SystemPreferred);

	Task<bool> OpenAsync(string uri, BrowserLaunchMode launchMode = BrowserLaunchMode.SystemPreferred)
		=> OpenAsync(new Uri(uri), launchMode);
}

/// <summary>Static access to <see cref="IBrowser"/>.</summary>
public static class Browser
{
	static IBrowser? _default;

	public static IBrowser Default => _default ??= new BrowserImplementation();

	public static Task<bool> OpenAsync(Uri uri, BrowserLaunchMode launchMode = BrowserLaunchMode.SystemPreferred) => Default.OpenAsync(uri, launchMode);

	public static Task<bool> OpenAsync(string uri, BrowserLaunchMode launchMode = BrowserLaunchMode.SystemPreferred) => Default.OpenAsync(uri, launchMode);
}

sealed class BrowserImplementation : IBrowser
{
	public async Task<bool> OpenAsync(Uri uri, BrowserLaunchMode launchMode = BrowserLaunchMode.SystemPreferred)
	{
		ArgumentNullException.ThrowIfNull(uri);
		await EssentialsJs.EnsureLoadedAsync();
		EssentialsJs.OpenWindow(uri.AbsoluteUri);
		return true;
	}
}
