namespace BlazorEssentials;

/// <summary>Thrown when the current browser does not support a feature.</summary>
public class FeatureNotSupportedException : NotSupportedException
{
	public FeatureNotSupportedException() { }

	public FeatureNotSupportedException(string? message) : base(message) { }

	public FeatureNotSupportedException(string? message, Exception? innerException) : base(message, innerException) { }
}

/// <summary>Thrown when the user or the browser denies a permission a feature needs.</summary>
public class PermissionException : UnauthorizedAccessException
{
	public PermissionException(string? message) : base(message) { }
}
