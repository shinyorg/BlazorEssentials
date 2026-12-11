using BlazorEssentials.Interop;

namespace BlazorEssentials;

public class MediaPickerOptions
{
	/// <summary>Browsers do not show a title on the file dialog; kept for API parity.</summary>
	public string? Title { get; set; }

	/// <summary>The most files a multi-pick returns; 0 for no limit. The browser cannot cap the dialog, so extra files are dropped.</summary>
	public int SelectionLimit { get; set; }
}

/// <summary>
/// Photo and video picking through &lt;input type="file"&gt;. Capture uses the input's capture attribute, which opens
/// the camera on phones and tablets. Call from a user gesture.
/// </summary>
public interface IMediaPicker
{
	/// <summary>True on touch-first devices, where the capture attribute opens the camera; desktop browsers would show a file dialog.</summary>
	bool IsCaptureSupported { get; }

	Task<FileResult?> PickPhotoAsync(MediaPickerOptions? options = null);

	Task<List<FileResult>> PickPhotosAsync(MediaPickerOptions? options = null);

	Task<FileResult?> CapturePhotoAsync(MediaPickerOptions? options = null);

	Task<FileResult?> PickVideoAsync(MediaPickerOptions? options = null);

	Task<List<FileResult>> PickVideosAsync(MediaPickerOptions? options = null);

	Task<FileResult?> CaptureVideoAsync(MediaPickerOptions? options = null);
}

/// <summary>Static access to <see cref="IMediaPicker"/>.</summary>
public static class MediaPicker
{
	static IMediaPicker? _default;

	public static IMediaPicker Default => _default ??= new MediaPickerImplementation();

	public static bool IsCaptureSupported => Default.IsCaptureSupported;

	public static Task<FileResult?> PickPhotoAsync(MediaPickerOptions? options = null) => Default.PickPhotoAsync(options);

	public static Task<List<FileResult>> PickPhotosAsync(MediaPickerOptions? options = null) => Default.PickPhotosAsync(options);

	public static Task<FileResult?> CapturePhotoAsync(MediaPickerOptions? options = null) => Default.CapturePhotoAsync(options);

	public static Task<FileResult?> PickVideoAsync(MediaPickerOptions? options = null) => Default.PickVideoAsync(options);

	public static Task<List<FileResult>> PickVideosAsync(MediaPickerOptions? options = null) => Default.PickVideosAsync(options);

	public static Task<FileResult?> CaptureVideoAsync(MediaPickerOptions? options = null) => Default.CaptureVideoAsync(options);
}

sealed class MediaPickerImplementation : IMediaPicker
{
	public bool IsCaptureSupported => BrowserJs.MatchMedia("(pointer: coarse)");

	public async Task<FileResult?> PickPhotoAsync(MediaPickerOptions? options = null)
		=> (await FilePickerImplementation.PickFilesAsync("image/*", multiple: false, capture: null)).FirstOrDefault();

	public async Task<List<FileResult>> PickPhotosAsync(MediaPickerOptions? options = null)
		=> Limit(await FilePickerImplementation.PickFilesAsync("image/*", multiple: true, capture: null), options);

	public Task<FileResult?> CapturePhotoAsync(MediaPickerOptions? options = null) => CaptureAsync("image/*");

	public async Task<FileResult?> PickVideoAsync(MediaPickerOptions? options = null)
		=> (await FilePickerImplementation.PickFilesAsync("video/*", multiple: false, capture: null)).FirstOrDefault();

	public async Task<List<FileResult>> PickVideosAsync(MediaPickerOptions? options = null)
		=> Limit(await FilePickerImplementation.PickFilesAsync("video/*", multiple: true, capture: null), options);

	public Task<FileResult?> CaptureVideoAsync(MediaPickerOptions? options = null) => CaptureAsync("video/*");

	async Task<FileResult?> CaptureAsync(string accept)
	{
		if (!IsCaptureSupported)
			throw new FeatureNotSupportedException("Camera capture is only available on touch devices in the browser.");
		return (await FilePickerImplementation.PickFilesAsync(accept, multiple: false, capture: "environment")).FirstOrDefault();
	}

	static List<FileResult> Limit(List<FileResult> files, MediaPickerOptions? options)
		=> options is { SelectionLimit: > 0 } ? files.Take(options.SelectionLimit).ToList() : files;
}
