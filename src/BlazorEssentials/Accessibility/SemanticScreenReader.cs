using BlazorEssentials.Interop;

namespace BlazorEssentials;

/// <summary>Announces text to screen readers through a visually hidden aria-live region.</summary>
public interface ISemanticScreenReader
{
	void Announce(string text);
}

/// <summary>Static access to <see cref="ISemanticScreenReader"/>.</summary>
public static class SemanticScreenReader
{
	static ISemanticScreenReader? _default;

	public static ISemanticScreenReader Default => _default ??= new SemanticScreenReaderImplementation();

	public static void Announce(string text) => Default.Announce(text);
}

sealed class SemanticScreenReaderImplementation : ISemanticScreenReader
{
	public void Announce(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		EssentialsJs.WhenLoaded(() => EssentialsJs.Announce(text));
	}
}
