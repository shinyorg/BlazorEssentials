using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>
/// A file type filter, written as the values of an &lt;input accept&gt; attribute: MIME types (<c>image/png</c>,
/// <c>image/*</c>) and/or extensions (<c>.pdf</c>).
/// </summary>
public sealed class FilePickerFileType(params IEnumerable<string> acceptTypes)
{
	public IReadOnlyList<string> Value { get; } = acceptTypes.Where(t => !string.IsNullOrWhiteSpace(t)).ToArray();

	public static FilePickerFileType Images { get; } = new("image/*");

	public static FilePickerFileType Png { get; } = new("image/png", ".png");

	public static FilePickerFileType Jpeg { get; } = new("image/jpeg", ".jpg", ".jpeg");

	public static FilePickerFileType Videos { get; } = new("video/*");

	public static FilePickerFileType Pdf { get; } = new("application/pdf", ".pdf");

	/// <summary>The &lt;input accept&gt; string, or null for any file.</summary>
	internal string? Accept => Value.Count > 0 ? string.Join(',', Value) : null;
}

public class PickOptions
{
	public static PickOptions Default { get; } = new();

	public static PickOptions Images { get; } = new() { FileTypes = FilePickerFileType.Images };

	/// <summary>Browsers do not show a title on the file dialog; kept for API parity.</summary>
	public string? PickerTitle { get; set; }

	/// <summary>The files offered; null for any file.</summary>
	public FilePickerFileType? FileTypes { get; set; }
}

/// <summary>
/// Picks files through the browser's file dialog. Call it from a user gesture (a click handler) or the browser blocks
/// the dialog. Picked files are copied into the in-memory file system.
/// </summary>
public interface IFilePicker
{
	/// <summary>Picks one file; null when the user cancels.</summary>
	Task<FileResult?> PickAsync(PickOptions? options = null);

	/// <summary>Picks files; empty when the user cancels.</summary>
	Task<IEnumerable<FileResult>> PickMultipleAsync(PickOptions? options = null);
}

/// <summary>Static access to <see cref="IFilePicker"/>.</summary>
public static class FilePicker
{
	static IFilePicker? _default;

	public static IFilePicker Default => _default ??= new FilePickerImplementation();

	public static Task<FileResult?> PickAsync(PickOptions? options = null) => Default.PickAsync(options);

	public static Task<IEnumerable<FileResult>> PickMultipleAsync(PickOptions? options = null) => Default.PickMultipleAsync(options);
}

/// <summary>File picking through a hidden &lt;input type="file"&gt;.</summary>
sealed class FilePickerImplementation : IFilePicker
{
	public async Task<FileResult?> PickAsync(PickOptions? options = null)
		=> (await PickFilesAsync(options?.FileTypes?.Accept, multiple: false, capture: null)).FirstOrDefault();

	public async Task<IEnumerable<FileResult>> PickMultipleAsync(PickOptions? options = null)
		=> await PickFilesAsync(options?.FileTypes?.Accept, multiple: true, capture: null);

	internal static async Task<List<FileResult>> PickFilesAsync(string? accept, bool multiple, string? capture)
	{
		await EssentialsJs.EnsureLoadedAsync();
		var batch = await EssentialsJs.PickFiles(accept, multiple, capture);
		var results = new List<FileResult>();
		if (batch == 0)
			return results;

		try
		{
			var folder = Path.Combine(Path.GetTempPath(), "essentials", "cache", "picked", Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(folder);
			var count = EssentialsJs.BatchCount(batch);
			for (var i = 0; i < count; i++)
			{
				var name = Path.GetFileName(EssentialsJs.BatchFileName(batch, i));
				if (string.IsNullOrEmpty(name))
					name = $"file{i}";
				var type = EssentialsJs.BatchFileType(batch, i);
				var bytes = EssentialsJs.TakeBuffer(await EssentialsJs.BatchFileRead(batch, i));
				var path = Path.Combine(folder, name);
				await File.WriteAllBytesAsync(path, bytes);
				results.Add(new FileResult(path, type));
			}
		}
		finally
		{
			EssentialsJs.ReleaseBatch(batch);
		}
		return results;
	}
}
