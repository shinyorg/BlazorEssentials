using BlazorEssentials.Interop;

namespace BlazorEssentials;

public class EmailMessage
{
	public EmailMessage() { }

	public EmailMessage(string subject, string body, params string[] to)
	{
		Subject = subject;
		Body = body;
		To = to.ToList();
	}

	public string? Subject { get; set; }

	public string? Body { get; set; }

	public List<string>? To { get; set; } = [];

	public List<string>? Cc { get; set; } = [];

	public List<string>? Bcc { get; set; } = [];
}

/// <summary>Composes through the user's mailto: handler. mailto: links cannot carry attachments.</summary>
public interface IEmail
{
	bool IsComposeSupported { get; }

	Task ComposeAsync(EmailMessage? message);

	Task ComposeAsync() => ComposeAsync(null);

	Task ComposeAsync(string subject, string body, params string[] to) => ComposeAsync(new EmailMessage(subject, body, to));
}

/// <summary>Static access to <see cref="IEmail"/>.</summary>
public static class Email
{
	static IEmail? _default;

	public static IEmail Default => _default ??= new EmailImplementation();

	public static bool IsComposeSupported => Default.IsComposeSupported;

	public static Task ComposeAsync() => Default.ComposeAsync();

	public static Task ComposeAsync(EmailMessage? message) => Default.ComposeAsync(message);

	public static Task ComposeAsync(string subject, string body, params string[] to) => Default.ComposeAsync(subject, body, to);
}

sealed class EmailImplementation : IEmail
{
	public bool IsComposeSupported => true;

	public async Task ComposeAsync(EmailMessage? message)
	{
		var query = new List<string>();
		Add(query, "cc", message?.Cc);
		Add(query, "bcc", message?.Bcc);
		if (!string.IsNullOrEmpty(message?.Subject))
			query.Add("subject=" + Uri.EscapeDataString(message.Subject));
		if (!string.IsNullOrEmpty(message?.Body))
			query.Add("body=" + Uri.EscapeDataString(message.Body));

		var to = string.Join(',', message?.To?.Select(Uri.EscapeDataString) ?? []);
		await EssentialsJs.EnsureLoadedAsync();
		EssentialsJs.Navigate($"mailto:{to}{(query.Count > 0 ? "?" + string.Join('&', query) : "")}");
	}

	static void Add(List<string> query, string name, List<string>? recipients)
	{
		if (recipients is { Count: > 0 })
			query.Add(name + "=" + string.Join(',', recipients.Select(Uri.EscapeDataString)));
	}
}
