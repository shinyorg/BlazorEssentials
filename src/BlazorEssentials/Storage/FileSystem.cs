using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>App directories and files deployed with the app.</summary>
public interface IFileSystem
{
	/// <summary>A cache folder in the in-memory file system; cleared when the page reloads.</summary>
	string CacheDirectory { get; }

	/// <summary>A data folder in the in-memory file system; cleared when the page reloads. Use <see cref="IPreferences"/> for data that must persist.</summary>
	string AppDataDirectory { get; }

	/// <summary>Opens a file deployed with the app (anything under the app's wwwroot), by path relative to the base URI.</summary>
	Task<Stream> OpenAppPackageFileAsync(string filename);

	Task<bool> AppPackageFileExistsAsync(string filename);
}

/// <summary>Static access to <see cref="IFileSystem"/>.</summary>
public static class FileSystem
{
	static IFileSystem? _default;

	public static IFileSystem Default => _default ??= new FileSystemImplementation();

	public static string CacheDirectory => Default.CacheDirectory;

	public static string AppDataDirectory => Default.AppDataDirectory;

	public static Task<Stream> OpenAppPackageFileAsync(string filename) => Default.OpenAppPackageFileAsync(filename);

	public static Task<bool> AppPackageFileExistsAsync(string filename) => Default.AppPackageFileExistsAsync(filename);
}

/// <summary>
/// Cache and app data live in the WebAssembly runtime's in-memory file system: they work with System.IO but are
/// discarded when the page reloads. App package files are the app's static web assets, fetched over HTTP.
/// </summary>
sealed class FileSystemImplementation : IFileSystem
{
	static readonly HttpClient Http = new();

	public string CacheDirectory => Ensure(Path.Combine(Path.GetTempPath(), "essentials", "cache"));

	public string AppDataDirectory => Ensure(Path.Combine(Path.GetTempPath(), "essentials", "data"));

	public async Task<Stream> OpenAppPackageFileAsync(string filename)
	{
		using var response = await Http.GetAsync(PackageUri(filename));
		if (!response.IsSuccessStatusCode)
			throw new FileNotFoundException($"App package file '{filename}' was not found ({(int)response.StatusCode}).", filename);

		// Buffered rather than the live response body: a synchronous read of a browser fetch body can only wait on
		// the one thread there is. App package files are small and are read whole anyway.
		return new MemoryStream(await response.Content.ReadAsByteArrayAsync(), writable: false);
	}

	public async Task<bool> AppPackageFileExistsAsync(string filename)
	{
		using var request = new HttpRequestMessage(HttpMethod.Head, PackageUri(filename));
		using var response = await Http.SendAsync(request);
		return response.IsSuccessStatusCode;
	}

	static Uri PackageUri(string filename)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(filename);
		var relative = filename.Replace('\\', '/').TrimStart('/');
		var baseUri = new Uri(BrowserJs.BaseUri);
		return new Uri(baseUri, Uri.EscapeDataString(relative).Replace("%2F", "/"));
	}

	static string Ensure(string path)
	{
		Directory.CreateDirectory(path);
		return path;
	}
}
