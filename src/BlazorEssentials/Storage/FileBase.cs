namespace BlazorEssentials;

/// <summary>
/// A file in the WebAssembly runtime's in-memory file system. Picked files are copied there so they open by path with
/// System.IO; like everything in that file system, they are gone when the page reloads.
/// </summary>
public abstract class FileBase
{
	string? _fileName;
	string? _contentType;

	protected FileBase(string fullPath, string? contentType = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
		FullPath = fullPath;
		_contentType = string.IsNullOrWhiteSpace(contentType) ? null : contentType;
	}

	/// <summary>The file's path in the in-memory file system.</summary>
	public string FullPath { get; }

	/// <summary>The file name, by default the last segment of <see cref="FullPath"/>.</summary>
	public string FileName
	{
		get => _fileName ?? Path.GetFileName(FullPath);
		set => _fileName = value;
	}

	/// <summary>The MIME type: the one given, or one inferred from the extension.</summary>
	public string ContentType
	{
		get => _contentType ??= ContentTypes.FromExtension(Path.GetExtension(FileName));
		set => _contentType = value;
	}

	public Task<Stream> OpenReadAsync() => Task.FromResult<Stream>(File.OpenRead(FullPath));
}

/// <summary>A file returned by <see cref="IFilePicker"/> or <see cref="IMediaPicker"/>.</summary>
public class FileResult(string fullPath, string? contentType = null) : FileBase(fullPath, contentType);

/// <summary>A file handed to <see cref="ILauncher.OpenAsync(OpenFileRequest)"/>.</summary>
public class ReadOnlyFile(string fullPath, string? contentType = null) : FileBase(fullPath, contentType);

/// <summary>A file to share through <see cref="IShare"/>.</summary>
public class ShareFile(string fullPath, string? contentType = null) : FileBase(fullPath, contentType);

static class ContentTypes
{
	static readonly Dictionary<string, string> Known = new(StringComparer.OrdinalIgnoreCase)
	{
		[".txt"] = "text/plain",
		[".csv"] = "text/csv",
		[".html"] = "text/html",
		[".htm"] = "text/html",
		[".json"] = "application/json",
		[".xml"] = "application/xml",
		[".pdf"] = "application/pdf",
		[".zip"] = "application/zip",
		[".png"] = "image/png",
		[".jpg"] = "image/jpeg",
		[".jpeg"] = "image/jpeg",
		[".gif"] = "image/gif",
		[".webp"] = "image/webp",
		[".svg"] = "image/svg+xml",
		[".bmp"] = "image/bmp",
		[".heic"] = "image/heic",
		[".mp4"] = "video/mp4",
		[".mov"] = "video/quicktime",
		[".webm"] = "video/webm",
		[".mp3"] = "audio/mpeg",
		[".wav"] = "audio/wav",
		[".ogg"] = "audio/ogg",
	};

	public static string FromExtension(string? extension)
		=> extension is not null && Known.TryGetValue(extension, out var type) ? type : "application/octet-stream";
}
