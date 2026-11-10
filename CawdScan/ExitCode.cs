namespace CSharpV.Cawd.Scan;

/// <summary>
/// Defines the exit codes of the application.
/// </summary>
internal enum ExitCode
{
    /// <summary>
    /// No error occurred, whether the projects are supported or not.
    /// </summary>
    Success = 0,

    /// <summary>
    /// The command line is invalid, as reported by the <c>McMaster.Extensions.CommandLineUtils</c> package.
    /// </summary>
    InvalidCommandLine = 1,

    /// <summary>
    /// The project or solution could not be loaded.
    /// </summary>
    CannotLoadProject = 2,

    /// <summary>
    /// One of the projects could not be compiled.
    /// </summary>
    CannotCompileProject = 3,
}
