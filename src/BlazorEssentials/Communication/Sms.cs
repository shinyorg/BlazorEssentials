using System.Text;
using BlazorEssentials.Interop;

namespace BlazorEssentials;

public class SmsMessage
{
	public SmsMessage() { }

	public SmsMessage(string body, string? recipient)
	{
		Body = body;
		if (!string.IsNullOrWhiteSpace(recipient))
			Recipients.Add(recipient);
	}

	public SmsMessage(string body, IEnumerable<string> recipients)
	{
		Body = body;
		Recipients.AddRange(recipients.Where(r => !string.IsNullOrWhiteSpace(r)));
	}

	public string? Body { get; set; }

	public List<string> Recipients { get; set; } = [];
}

/// <summary>Composes through the sms: handler.</summary>
public interface ISms
{
	bool IsComposeSupported { get; }

	Task ComposeAsync(SmsMessage? message);

	Task ComposeAsync() => ComposeAsync(null);
}

/// <summary>Static access to <see cref="ISms"/>.</summary>
public static class Sms
{
	static ISms? _default;

	public static ISms Default => _default ??= new SmsImplementation();

	public static bool IsComposeSupported => Default.IsComposeSupported;

	public static Task ComposeAsync() => Default.ComposeAsync();

	public static Task ComposeAsync(SmsMessage? message) => Default.ComposeAsync(message);
}

sealed class SmsImplementation : ISms
{
	public bool IsComposeSupported => true;

	public async Task ComposeAsync(SmsMessage? message)
	{
		var sb = new StringBuilder("sms:");
		if (message?.Recipients is { Count: > 0 } recipients)
			sb.Append(string.Join(',', recipients.Select(Uri.EscapeDataString)));
		if (!string.IsNullOrEmpty(message?.Body))
			sb.Append("?body=").Append(Uri.EscapeDataString(message.Body));
		await EssentialsJs.EnsureLoadedAsync();
		EssentialsJs.Navigate(sb.ToString());
	}
}
