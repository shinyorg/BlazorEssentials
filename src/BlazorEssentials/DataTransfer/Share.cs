using BlazorEssentials.Interop;

namespace BlazorEssentials;

public class ShareTextRequest
{
	public ShareTextRequest() { }

	public ShareTextRequest(string text) => Text = text;

	public ShareTextRequest(string text, string title)
	{
		Text = text;
		Title = title;
	}

	public string? Title { get; set; }

	public string? Subject { get; set; }

	public string? Text { get; set; }

	public string? Uri { get; set; }
}

public class ShareFileRequest
{
	public ShareFileRequest() { }

	public ShareFileRequest(string? title, ShareFile file)
	{
		Title = title;
		File = file;
	}

	public string? Title { get; set; }

	public ShareFile? File { get; set; }
}

public class ShareMultipleFilesRequest
{
	public ShareMultipleFilesRequest() { }

	public ShareMultipleFilesRequest(string? title, IEnumerable<ShareFile> files)
	{
		Title = title;
		Files = files.ToList();
	}

	public string? Title { get; set; }

	public List<ShareFile>? Files { get; set; }
}

/// <summary>
/// Web Share API. Where sharing is unavailable (most desktop browsers, especially for files), text falls back to the
/// clipboard and files fall back to downloads. Call from a user gesture.
/// </summary>
public interface IShare
{
	Task RequestAsync(ShareTextRequest request);

	Task RequestAsync(ShareFileRequest request);

	Task RequestAsync(ShareMultipleFilesRequest request);

	Task RequestAsync(string text) => RequestAsync(new ShareTextRequest(text));

	Task RequestAsync(string text, string title) => RequestAsync(new ShareTextRequest(text, title));
}

/// <summary>Static access to <see cref="IShare"/>.</summary>
public static class Share
{
	static IShare? _default;

	public static IShare Default => _default ??= new ShareImplementation(Clipboard.Default);

	public static Task RequestAsync(ShareTextRequest request) => Default.RequestAsync(request);

	public static Task RequestAsync(ShareFileRequest request) => Default.RequestAsync(request);

	public static Task RequestAsync(ShareMultipleFilesRequest request) => Default.RequestAsync(request);

	public static Task RequestAsync(string text) => Default.RequestAsync(text);

	public static Task RequestAsync(string text, string title) => Default.RequestAsync(text, title);
}

sealed class ShareImplementation(IClipboard clipboard) : IShare
{
	public async Task RequestAsync(ShareTextRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);
		await EssentialsJs.EnsureLoadedAsync();
		if (EssentialsJs.CanShare(withFiles: false))
		{
			await EssentialsJs.Share(request.Title ?? request.Subject, request.Text, request.Uri, withFiles: false);
			return;
		}

		var text = string.Join(Environment.NewLine, new[] { request.Text, request.Uri }.Where(s => !string.IsNullOrEmpty(s)));
		if (text.Length == 0)
			throw new FeatureNotSupportedException("Sharing is not supported in this browser.");
		await clipboard.SetTextAsync(text);
	}

	public Task RequestAsync(ShareFileRequest request)
	{
		ArgumentNullException.ThrowIfNull(request?.File);
		return ShareFilesAsync(request.Title, [request.File]);
	}

	public Task RequestAsync(ShareMultipleFilesRequest request)
	{
		ArgumentNullException.ThrowIfNull(request?.Files);
		return ShareFilesAsync(request.Title, request.Files);
	}

	static async Task ShareFilesAsync(string? title, IEnumerable<FileBase> files)
	{
		await EssentialsJs.EnsureLoadedAsync();
		var list = files.ToList();
		EssentialsJs.ClearShareFiles();
		foreach (var file in list)
		{
			var bytes = await File.ReadAllBytesAsync(file.FullPath);
			EssentialsJs.AddShareFile(new ArraySegment<byte>(bytes), file.FileName, file.ContentType);
		}

		if (EssentialsJs.CanShare(withFiles: true))
		{
			await EssentialsJs.Share(title, null, null, withFiles: true);
			return;
		}

		EssentialsJs.ClearShareFiles();
		foreach (var file in list)
		{
			var bytes = await File.ReadAllBytesAsync(file.FullPath);
			EssentialsJs.Download(new ArraySegment<byte>(bytes), file.FileName, file.ContentType);
		}
	}
}
