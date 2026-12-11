using BlazorEssentials.Interop;

namespace BlazorEssentials;

public class OpenFileRequest
{
	public OpenFileRequest() { }

	public OpenFileRequest(string? title, ReadOnlyFile file)
	{
		Title = title;
		File = file;
	}

	public OpenFileRequest(string? title, FileBase file) : this(title, new ReadOnlyFile(file.FullPath, file.ContentType)) { }

	public string? Title { get; set; }

	public ReadOnlyFile? File { get; set; }
}

/// <summary>Opens URIs (web pages and mailto:, tel:, sms:, geo: handlers) and files.</summary>
public interface ILauncher
{
	Task<bool> CanOpenAsync(Uri uri);

	Task<bool> OpenAsync(Uri uri);

	/// <summary>Files are offered as a download; the browser decides how to open them.</summary>
	Task<bool> OpenAsync(OpenFileRequest request);

	Task<bool> TryOpenAsync(Uri uri);

	Task<bool> CanOpenAsync(string uri) => CanOpenAsync(new Uri(uri));

	Task<bool> OpenAsync(string uri) => OpenAsync(new Uri(uri));

	Task<bool> TryOpenAsync(string uri) => TryOpenAsync(new Uri(uri));
}

/// <summary>Static access to <see cref="ILauncher"/>.</summary>
public static class Launcher
{
	static ILauncher? _default;

	public static ILauncher Default => _default ??= new LauncherImplementation();

	public static Task<bool> CanOpenAsync(Uri uri) => Default.CanOpenAsync(uri);

	public static Task<bool> CanOpenAsync(string uri) => Default.CanOpenAsync(uri);

	public static Task<bool> OpenAsync(Uri uri) => Default.OpenAsync(uri);

	public static Task<bool> OpenAsync(string uri) => Default.OpenAsync(uri);

	public static Task<bool> OpenAsync(OpenFileRequest request) => Default.OpenAsync(request);

	public static Task<bool> TryOpenAsync(Uri uri) => Default.TryOpenAsync(uri);

	public static Task<bool> TryOpenAsync(string uri) => Default.TryOpenAsync(uri);
}

sealed class LauncherImplementation : ILauncher
{
	static readonly HashSet<string> TabSchemes = new(StringComparer.OrdinalIgnoreCase) { "http", "https", "ftp", "blob", "data" };
	static readonly HashSet<string> HandlerSchemes = new(StringComparer.OrdinalIgnoreCase) { "mailto", "tel", "sms", "geo" };

	public Task<bool> CanOpenAsync(Uri uri)
		=> Task.FromResult(uri is not null && (TabSchemes.Contains(uri.Scheme) || HandlerSchemes.Contains(uri.Scheme)));

	public async Task<bool> OpenAsync(Uri uri)
	{
		if (!await CanOpenAsync(uri))
			return false;
		await EssentialsJs.EnsureLoadedAsync();
		// Protocol handlers would leave an empty tab behind, so navigate in place for those.
		if (HandlerSchemes.Contains(uri.Scheme))
			EssentialsJs.Navigate(uri.AbsoluteUri);
		else
			EssentialsJs.OpenWindow(uri.AbsoluteUri);
		return true;
	}

	public async Task<bool> OpenAsync(OpenFileRequest request)
	{
		ArgumentNullException.ThrowIfNull(request?.File);
		await EssentialsJs.EnsureLoadedAsync();
		var bytes = await File.ReadAllBytesAsync(request.File.FullPath);
		EssentialsJs.Download(new ArraySegment<byte>(bytes), request.File.FileName, request.File.ContentType);
		return true;
	}

	public Task<bool> TryOpenAsync(Uri uri) => OpenAsync(uri);
}
