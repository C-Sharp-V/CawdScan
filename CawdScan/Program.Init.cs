namespace CSharpV.Cawd.Scan;

using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using McMaster.Extensions.CommandLineUtils;

/// <summary>
/// The CAWD scanner command line application.
/// </summary>
[Command(Name = CommandName, Description = "Checks whether the C# projects of a solution, or a project and the projects it depends on, are supported by the CAWD toolchain.")]
[HelpOption]
internal partial class Program
{
    /// <summary>
    /// The name of the command, as installed by the tool package of this configuration.
    /// </summary>
#if DEBUG
    internal const string CommandName = "cawdscan-debug";
#else
    internal const string CommandName = "cawdscan";
#endif

    #region Init
    /// <summary>
    /// Program entry point.
    /// </summary>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    public static Task<int> Main(string[] arguments) => RunAsync(PhysicalConsole.Singleton, arguments);

    /// <summary>
    /// Runs the application with the specified console.
    /// </summary>
    /// <param name="console">The console that receives the output of the application.</param>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    internal static Task<int> RunAsync(IConsole console, string[] arguments)
        => CommandLineApplication.ExecuteAsync<Program>(console, arguments);
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path to the project or solution file.
    /// </summary>
    [Argument(0, Name = "path", Description = "The path to a .csproj, .sln or .slnx file.")]
    [Required]
    public required string InputPath { get; init; }

    /// <summary>
    /// Gets a value indicating whether the strongly typed classes of .resx files are generated when the projects are loaded. The default is <see langword="false"/>.
    /// </summary>
    [Option("--generate-resources", Description = "Generates the classes of .resx files, as a build does.")]
    public bool IsGeneratingResources { get; init; }
    #endregion
}
