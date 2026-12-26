namespace Wirasat.Core;

/// <summary>Base class for every error the application reports to the user.</summary>
public class WirasatException : Exception
{
    public WirasatException(string message) : base(message) { }
    public WirasatException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>The family described cannot exist (for example, a man with a husband).</summary>
public sealed class InvalidFamilyException : WirasatException
{
    public InvalidFamilyException(string message) : base(message) { }
}

/// <summary>The money figures are invalid or leave nothing to inherit.</summary>
public sealed class InvalidEstateException : WirasatException
{
    public InvalidEstateException(string message) : base(message) { }
}

/// <summary>The case is real but outside what this program can answer safely.</summary>
public sealed class UnsupportedCaseException : WirasatException
{
    public UnsupportedCaseException(string message) : base(message) { }
}

/// <summary>A saved case or report could not be read or written.</summary>
public sealed class CaseFileException : WirasatException
{
    public CaseFileException(string message, Exception inner) : base(message, inner) { }
}
