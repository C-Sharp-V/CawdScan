namespace CSharpV.Cawd.Scan;

/// <summary>
/// Defines the possible results of the check of a project.
/// </summary>
internal enum CheckStatus
{
    /// <summary>
    /// The project is supported.
    /// </summary>
    Supported,

    /// <summary>
    /// The project has top-level statements, and the library was not called.
    /// </summary>
    TopLevelStatements,

    /// <summary>
    /// The library reported a feature that is not supported.
    /// </summary>
    Unsupported,

    /// <summary>
    /// The library translated the project, but one of the projects it depends on is not supported.
    /// </summary>
    UnsupportedDependency,

    /// <summary>
    /// The library threw an exception.
    /// </summary>
    Exception,
}
