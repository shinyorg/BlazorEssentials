using BlazorEssentials.Interop;

namespace BlazorEssentials;

public record ContactPhone(string PhoneNumber)
{
	public override string ToString() => PhoneNumber;
}

public record ContactEmail(string EmailAddress)
{
	public override string ToString() => EmailAddress;
}

/// <summary>A contact the user picked.</summary>
public class Contact(string displayName, IReadOnlyList<ContactPhone> phones, IReadOnlyList<ContactEmail> emails)
{
	public string DisplayName { get; } = displayName;

	public IReadOnlyList<ContactPhone> Phones { get; } = phones;

	public IReadOnlyList<ContactEmail> Emails { get; } = emails;

	public override string ToString() => DisplayName;
}

/// <summary>
/// Contact Picker API (Chrome on Android). The browser never exposes the whole address book; the user picks one
/// contact. Call from a user gesture.
/// </summary>
public interface IContacts
{
	bool IsSupported { get; }

	/// <summary>Opens the contact picker; null when the user cancels.</summary>
	Task<Contact?> PickContactAsync();
}

/// <summary>Static access to <see cref="IContacts"/>.</summary>
public static class Contacts
{
	static IContacts? _default;

	public static IContacts Default => _default ??= new ContactsImplementation();

	public static bool IsSupported => Default.IsSupported;

	public static Task<Contact?> PickContactAsync() => Default.PickContactAsync();
}

sealed class ContactsImplementation : IContacts
{
	public bool IsSupported
		=> BrowserJs.Has(BrowserJs.Global("navigator"), "contacts") && System.Runtime.InteropServices.JavaScript.JSHost.GlobalThis.HasProperty("ContactsManager");

	public async Task<Contact?> PickContactAsync()
	{
		await EssentialsJs.EnsureLoadedAsync();
		if (!EssentialsJs.ContactsSupported())
			throw new FeatureNotSupportedException("This browser does not support the Contact Picker API.");

		var record = await EssentialsJs.PickContact();
		if (record is null)
			return null;

		var parts = record.Split('\u001f');
		var name = parts.ElementAtOrDefault(0) ?? string.Empty;
		var emails = Lines(parts.ElementAtOrDefault(1)).Select(e => new ContactEmail(e)).ToList();
		var phones = Lines(parts.ElementAtOrDefault(2)).Select(p => new ContactPhone(p)).ToList();
		return new Contact(name, phones, emails);
	}

	static IEnumerable<string> Lines(string? value)
		=> string.IsNullOrEmpty(value) ? [] : value.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}
