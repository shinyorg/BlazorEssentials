using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>A speech synthesis voice.</summary>
/// <param name="Language">The language code, such as "en".</param>
/// <param name="Country">The region code, such as "US"; empty when the voice has none.</param>
/// <param name="Name">The voice's display name.</param>
/// <param name="Id">The voice URI, which <see cref="SpeechOptions.Locale"/> selects by.</param>
public record Locale(string Language, string Country, string Name, string Id)
{
	public override string ToString() => Name;
}

public class SpeechOptions
{
	/// <summary>0 to 2; null for the browser default.</summary>
	public float? Pitch { get; set; }

	/// <summary>0 to 1; null for the browser default.</summary>
	public float? Volume { get; set; }

	/// <summary>0.1 to 10; null for the browser default.</summary>
	public float? Rate { get; set; }

	/// <summary>A voice from <see cref="ITextToSpeech.GetLocalesAsync"/>.</summary>
	public Locale? Locale { get; set; }
}

/// <summary>Web Speech API synthesis.</summary>
public interface ITextToSpeech
{
	/// <summary>The voices the browser offers.</summary>
	Task<IEnumerable<Locale>> GetLocalesAsync();

	/// <summary>Speaks <paramref name="text"/>, completing when it is finished. Cancelling stops all speech.</summary>
	Task SpeakAsync(string text, SpeechOptions? options = null, CancellationToken cancelToken = default);

	Task SpeakAsync(string text, CancellationToken cancelToken) => SpeakAsync(text, null, cancelToken);
}

/// <summary>Static access to <see cref="ITextToSpeech"/>.</summary>
public static class TextToSpeech
{
	static ITextToSpeech? _default;

	public static ITextToSpeech Default => _default ??= new TextToSpeechImplementation();

	public static Task<IEnumerable<Locale>> GetLocalesAsync() => Default.GetLocalesAsync();

	public static Task SpeakAsync(string text, SpeechOptions? options = null, CancellationToken cancelToken = default)
		=> Default.SpeakAsync(text, options, cancelToken);

	public static Task SpeakAsync(string text, CancellationToken cancelToken) => Default.SpeakAsync(text, cancelToken);
}

sealed class TextToSpeechImplementation : ITextToSpeech
{
	public async Task<IEnumerable<Locale>> GetLocalesAsync()
	{
		await EssentialsJs.EnsureLoadedAsync();
		var records = await EssentialsJs.GetVoices();
		return records.Split('\u001e', StringSplitOptions.RemoveEmptyEntries)
			.Select(r => r.Split('\u001f'))
			.Where(f => f.Length == 3)
			.Select(f =>
			{
				var lang = f[0];
				var dash = lang.IndexOf('-');
				return new Locale(dash > 0 ? lang[..dash] : lang, dash > 0 ? lang[(dash + 1)..] : string.Empty, f[1], f[2]);
			})
			.ToList();
	}

	public async Task SpeakAsync(string text, SpeechOptions? options = null, CancellationToken cancelToken = default)
	{
		ArgumentNullException.ThrowIfNull(text);
		await EssentialsJs.EnsureLoadedAsync();

		var locale = options?.Locale;
		var lang = locale is null ? null : string.IsNullOrEmpty(locale.Country) ? locale.Language : $"{locale.Language}-{locale.Country}";
		using var registration = cancelToken.Register(EssentialsJs.CancelSpeech);
		await EssentialsJs.Speak(text, locale?.Id, lang, options?.Pitch ?? -1, options?.Volume ?? -1, options?.Rate ?? -1);
		cancelToken.ThrowIfCancellationRequested();
	}
}
