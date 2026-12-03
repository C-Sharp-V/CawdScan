# Contract Analysis With Dafny - Scanner - Specifications

This is the specification document for the scanner application that is part of the Contract Analysis With Dafny (CAWD) toolchain.

## Summary

This section is informative only. It provides some context.

The scanner is a console application for the x64 platforms supported by .NET 10 (Windows, Linux and macOS), distributed as a dotnet tool. Developers use the tool to quickly check whether a code base, in the form of a project or solution, is supported by the CAWD toolchain.

A code base that is supported by the CAWD toolchain can be verified during compilation, validating the code contracts.

## Architecture

The command line application uses the `McMaster.Extensions.CommandLineUtils` package to parse the command line arguments.

It also imports the CAWD Translation library as a package, and once the arguments have been decoded, calls the library to check for support.

The application is distributed as a dotnet tool, see the [Packaging](#packaging) section. It handles only one project or solution at a time, and performs each operation sequentially: it never makes concurrent calls to the library.

The application uses version 1.2 of the library, whose API can be found in [the CAWD Translation library specification][cawd-translation-spec].

### Packaging

The application is packaged as a dotnet tool, with `dotnet pack`, in two variants:

| Variant | Package ID | Built from | Command name |
| ------- | ---------- | ---------- | ------------ |
| Release | `C-Sharp-V.CawdScan` | the `Release\|x64` configuration | `cawdscan` |
| Debug | `C-Sharp-V.CawdScan-Debug` | the `Debug\|x64` configuration | `cawdscan-debug` |

Both variants are RID-specific tools for the x64 runtime identifiers supported by .NET 10: `win-x64`, `linux-x64`, `linux-musl-x64` and `osx-x64`. The CAWD Translation library, and the contract catalog and data model packages it uses, are built for x64 only, so the arm64 runtime identifiers are not supported. Installing the tool on another platform, such as `linux-arm64`, fails, with a message from the .NET SDK that the platform is not supported. Each variant is therefore made of five packages, which are published together:
+ The package with the ID given above, which only declares the command name and the package to use for each supported platform.
+ One package for each runtime identifier, whose ID is the ID given above followed by a dot and the runtime identifier, such as `C-Sharp-V.CawdScan.win-x64` or `C-Sharp-V.CawdScan.linux-x64`. Each one contains the application and the assemblies it uses: those of the release variants of the CAWD Translation library, contract catalog and data model packages for the release variant, and those of their debug variants for the debug variant.

The release variant embeds the debugging information in the assembly of the application, so that the stack traces printed for an exception during the scan (see the [Calling The Library](#calling-the-library) section) include file names and line numbers for the methods of the application. The debug variant includes the debugging information files of the application and of the CAWD Translation library, contract catalog and data model assemblies, and its stack traces include file names and line numbers for the methods of all of them.

A variant is installed either as a global tool, with `dotnet tool install --global <package ID>`, or as a local tool of a directory tree, with `dotnet tool install <package ID>` in a directory that has a tool manifest (created with `dotnet new tool-manifest`). The release variant is then started with `cawdscan <arguments>` as a global tool, or `dotnet cawdscan <arguments>` as a local tool. The debug variant is started the same way, with `cawdscan-debug` instead of `cawdscan`. Since their command names differ, both variants can be installed side by side, globally or in the same tool manifest.

The arguments and options are the same in both variants, and are specified in the [Command Line Options](#command-line-options) section.

## Exit Codes

The exit code is non-zero if an error occurred, as specified in the table below.

| Name | Code | Reason |
| ---- | ---- | ------ |
| `InvalidCommandLine` | 1 | Errors reported by the `McMaster.Extensions.CommandLineUtils` package. |
| `CannotLoadProject` | 2 | One of the projects could not be loaded. |
| `CannotCompileProject` | 3 | One of the projects could not be compiled. |

If no error occurred, and whether any or all of the projects are unsupported, the exit code is zero. 

## Command Line Options

One positional argument:
+ The path to a `.csproj`, `.sln` or `.slnx` file. The file must exist, see the [Loading](#loading) section.

This argument is required: if missing, the error is reported by the `McMaster.Extensions.CommandLineUtils` package (exit code `InvalidCommandLine`).

One option:
+ `--generate-resources`: generates the strongly typed classes of `.resx` files when the projects are loaded, see the [Loading](#loading) section. Without this option, the scanner doesn't write to the projects it scans.

## Calling The Library

The application works as follows:

+ The project or solution is loaded, as specified in the [Loading](#loading) section.
  * If this fails, the corresponding error is displayed on stderr and the program exits with `CannotLoadProject`.
+ The projects to check are the C# projects of the solution, or the given project and all the projects it depends on, directly or indirectly. Other projects, such as Visual Basic or F# projects, are skipped: the library only supports C#. A project that targets several frameworks is loaded as one project per target framework, and each of them is checked separately.
+ The projects are put in the order specified in the [Order of Checks](#order-of-checks) section.
+ A Roslyn `Compilation` object is obtained for each project with `Project.GetCompilationAsync`.
  * If the compilation of a project has diagnostics with the `Error` severity, the project cannot be compiled. Each error is displayed on stderr, on its own line, as the project in the format of a dependency in the [Message Format](#message-format) section, followed by `: ` and the text of the diagnostic. After all projects are compiled, the program exits with `CannotCompileProject` if one of them cannot be compiled. The workspace always gives a compilation for a C# project.
+ For each project, in the order of checks:
  * A preliminary check is made: if the project has top-level statements, that is if one of the syntax trees of its compilation contains a `GlobalStatementSyntax` node, the project is not supported, and the steps below that call the library are skipped. The library doesn't support the `Program` class that C# generates for top-level statements.
  * The list of symbols to check is created. It contains all the named types declared in the project, that is the types of `Compilation.Assembly`, including nested types at any depth, since the library doesn't translate a nested type with the type that contains it. The types that C# generates for extension blocks are not listed: the library translates the members of an extension block through their implementation methods, in the class that declares the block. The kinds of types the library supports, and those it skips such as embedded types, are specified with the `Translate` method in [the CAWD Translation library specification][cawd-translation-spec]: a type of a kind that is not supported, such as a structure that is not readonly, makes the project unsupported.
  * The list of compilations is created. It contains the compilation of the project, followed by the compilations of all the projects it depends on, directly or indirectly, in the order of checks. For a dependency that targets several frameworks, it is the compilation of the target framework that the project uses, as resolved by MSBuild.
  * An instance of the `Translator` class is created with `TranslatorFactory.Create`, with a `TranslatorOptions` object that has the default value of all its properties.
  * The application calls the `Translate` method with the list of compilations and the list of symbols. All exceptions are caught, including those thrown by `TranslatorFactory.Create`.
  * The result of the check is determined, as specified in the [Result of a Check](#result-of-a-check) section, and displayed on stdout, as specified in the [Message Format](#message-format) section.
+ The application exits with exit code `0`.

### Loading

The application first checks the file given on the command line. If it doesn't exist, the message `File '<path>' does not exist.` is displayed on stderr. If its extension is not `.csproj`, `.sln` or `.slnx`, compared case-insensitively, the message is `File '<path>' is not a .csproj, .sln or .slnx file.` In both cases, `<path>` is the path as given on the command line, and the program exits with `CannotLoadProject`.

Then the application opens the solution or the project with the `MSBuildWorkspace` class of the `Microsoft.CodeAnalysis.Workspaces.MSBuild` package: `OpenSolutionAsync` for a `.sln` or `.slnx` file, and `OpenProjectAsync` for a `.csproj` file, which also loads the projects it references. The version of the Roslyn packages is the version the library supports.

The following is informative:
+ The workspace evaluates projects with MSBuild in a separate build host process, which it starts with the .NET SDK. The tool therefore requires a .NET SDK, not only the .NET runtime, and the build host files of the package must be included in each tool package.
+ The workspace doesn't restore packages: a project must be restored before it is scanned, as before it is built.
+ The workspace runs only the `Compile` target of each project, not a full build. Code that a build generates in other targets is therefore missing from the compilation, and the project cannot be compiled. This is the case of the strongly typed class of a `.resx` file, whose uses give errors such as CS0103 or CS0246.

With the `--generate-resources` option, the workspace is created with the `CustomAfterMicrosoftCommonTargets` global property set to the path of the `GenerateResources.targets` file, which is in the directory of the application and part of each tool package. This file declares a target that runs before `CoreCompile` and depends on `PrepareResources`, so that the strongly typed classes of `.resx` files are generated and compiled as in a build. As in a build, the generated files are written to the intermediate output folder of the projects, usually `obj`. A `CustomAfterMicrosoftCommonTargets` property that a project sets itself is replaced by the global property.

Loading fails if the open method throws, in which case the message of the exception is displayed on stderr, or if the workspace reports diagnostics of the `Failure` kind, in which case their messages are displayed on stderr. Diagnostics of the `Warning` kind are ignored. A `Failure` diagnostic for a project that is not a C# project is also ignored, since the workspace skips such a project: the diagnostic has no property that gives its project, so it is recognized by its message, whose first quoted text is the path of a project file whose extension ends with `proj` but is not `.csproj`, such as `Cannot open project 'Fs.fsproj' because the file extension '.fsproj' is not associated with a language.`

### Order of Checks

The projects are checked so that each project is checked after all the projects it depends on. The order is set as follows:
+ First, the leaf projects, which don't depend on any other project.
+ Then, the projects whose dependencies are all already listed.
+ This step is repeated until all projects are listed.

At each step, the projects are listed in the order in which the workspace loaded them. The workspace loads the projects that a project references before the project itself, so this order can differ from the order of the solution file. Since MSBuild doesn't allow circular project references, every project gets listed.

### Result of a Check

The result of the check of a project is one of the following:
+ **Not supported because of top-level statements**: the project failed the preliminary check, and the library was not called.
+ **Exception**: `TranslatorFactory.Create` or `Translate` threw an exception.
+ **Not supported**: `Translate` returned the `Unsupported` status. The reasons are all the elements of the `UnsupportedFeatures` of the result, in the order the library returns them. The list can include features located in the code of a project that the project depends on, since the library translates the source of the dependencies that the project uses. It is kept as the library returns it.
+ **Not supported because of a dependency**: `Translate` returned the `Success` status, but one of the projects the project depends on directly is not supported, for any of these reasons, or its check threw an exception. The reason is the first such project, in the order of checks.
+ **Supported**: `Translate` returned the `Success` status, and all the projects the project depends on directly are supported. The types and members excluded from the verification are all the elements of the `UnverifiedSymbols` of the result, in the order the library returns them. As for unsupported features, the list can include types and members of a project that the project depends on, if the project uses them, and it is kept as the library returns it.

A project with excluded types or members is supported, and so is a project that depends on it: the library declares the excluded code and verifies its callers against these declarations, but the excluded code itself is trusted, not verified. The result shows that the verification of the project is not complete.

The library may translate a project successfully if the project uses none of the types that make a dependency unsupported. Even so, the project is not supported, since its dependency cannot be verified. The check of the project is still run, so that any exception it throws is shown.

## Miscellaneous

### Help

The `--help` command line option displays help using the default behavior from the `McMaster.Extensions.CommandLineUtils` package.

The command name shown in the help is the command name of the variant, see the [Packaging](#packaging) section: `cawdscan` for the release variant, and `cawdscan-debug` for the debug variant.

### Progress

While the projects are checked, the program displays a progress bar in yellow on a single line of stdout, rewritten at each update, for example:

```
[████████████████░░░░░░░░░░░░░░░░░░░░░░░░]  42% | project 3/7
```

The progress comes from the `Heartbeat` callback of `TranslatorOptions`, which receives the progress of the translation of a project as a percentage. The overall percentage gives each project the same share: for the project at the 0-based index `i` of `n` projects checked, with a translation progress `p`, it is `(i * 100 + p) / n`, rounded down. A project not translated, because of top-level statements, keeps the percentage reached before it. The line is rewritten only when the overall percentage changes.

When all projects are checked, the bar is erased before the results are displayed. If stdout is redirected, the bar is not displayed, so that the results are not mixed with it.

### Message Format

When all projects are checked, the program displays the results on the console with the following format, once per project file, grouping the results of all its target frameworks. The project files are displayed in the order in which their first target framework was checked, and the target frameworks of a project file in the order they were checked:

```
{0}:
  ({2}) {1}
```

Where:
+ `{0}` is the path to the project relative to the solution root, extension included, using `/` for directory separator. For example `CawdScan/CawdScan.csproj`. If the argument is a project file, paths are displayed relative to the project directory.
+ `{1}` is:
  * `Supported.` if the project is supported and excludes no type or member from the verification.
  * `Supported, ` followed by the number of excluded types and members returned from the library, then ` excluded.`, if the project is supported and excludes types or members from the verification. Each excluded type or member is then displayed on its own line, in the order the library returns them, after the indentation of the `({2}) {1}` line and four more spaces, in the format specified below.
  * `Not Supported: top-level statements.` if the project failed the preliminary check.
  * `Not Supported: ` followed by the number of unsupported features returned from the library, then ` feature.` if there is one or ` features.` otherwise, if the project is not supported because of these features. Each feature is then displayed on its own line, in the order the library returns them, after the indentation of the `({2}) {1}` line and four more spaces, in the format specified below. The format is the same whether there is one feature or several.
  * `Not Supported: depends on ` followed by the dependency in the format of `{0}`, then by ` ({2})` if the dependency targets several frameworks, then by `.`, if the project is not supported because of a dependency.
  * `Exception: ` followed by the text returned by `Exception.ToString()`, if an exception occurred during the check. This text contains the type and message of the exception, its inner exceptions and its stack trace. Its first line is displayed after `Exception: `, and each of the following lines on its own line, after the indentation of the `({2}) {1}` line and four more spaces.
+ `{2}` is the optional target framework, displayed only if there are multiple of them, in which case there is one `({2}) {1}` line per target. If there is only one target, `({2}) ` is omitted.

An unsupported feature is displayed as its location, followed by `: ` and its `Message`. The message begins with the identifier of the code of the feature, such as `CAWD4002: goto case is not supported.` The location is the path of the file that contains the feature, in the format of `{0}`, followed by `(<line>,<column>)`, where `<line>` and `<column>` are the 1-based line and column of the start of its span, as given by `Location.GetLineSpan()`. If the feature has no location in a source file, such as `Location.None`, the location and the `: ` that follows it are omitted.

An excluded type or member is displayed as its location, in the format of the location of an unsupported feature, followed by `: ` and its `Name`, then by `: ` and its `Description`. If the description is empty, the `: ` that precedes it is omitted. If the type or member has no location in a source file, the location and the `: ` that follows it are omitted.

For example, with a project that targets two frameworks, a project that depends on it, and a project with an excluded type:

```
Core/Core.csproj:
  (net8.0) Not Supported: 3 features.
      Core/Scanner.cs(42,13): CAWD4002: goto case is not supported.
      Core/Scanner.cs(57,9): CAWD4002: goto case is not supported.
      CAWD1005: <message of a feature without location>
  (net10.0) Supported.
Core.Tests/Core.Tests.csproj:
  Not Supported: depends on Core/Core.csproj (net8.0).
Models/Models.csproj:
  Supported, 1 excluded.
      Models/ConditionSourceJsonConverter.cs(8,23): CSharpV.Models.ConditionSourceJsonConverter: Only called by the System.Text.Json source generator.
```

Excluded types and members don't contribute to the summary of unsupported features.

The display is on stdout.

### Summary

After the results of all projects, if at least one project is not supported because of features returned from the library, the program displays a summary of these features on stdout, with the following format:

```
Unsupported features:
  {3} {4}
```

There is one `{3} {4}` line per code, where:
+ `{4}` is the identifier of the code, `CAWD` followed by the value of the `Code` of the feature in four decimal digits, such as `CAWD4002`. It is created from `Code`, not taken from the message.
+ `{3}` is the number of distinct features with this code over all the checks of the run, right-aligned to the width of the largest number. Two features are the same if they have the same `Code` and `Message`, and locations with the same file path and span, as given by `Location.GetLineSpan()`. The `Location` objects themselves are not compared, since each check has its own syntax trees, even for the same file. A feature is therefore counted once if it is returned for several target frameworks of a project, or both for a project and for a project that depends on it.

The lines are sorted by decreasing number, then by increasing code value.

Projects not supported because of top-level statements, because of a dependency, or because of an exception don't contribute to the summary.

For example:

```
Unsupported features:
  12 CAWD4002
   3 CAWD1005
```

The following is informative. The summary helps decide which features to implement first to support a code base. The number of features measures the work needed only roughly: the library abandons the unit of code that contains an unsupported feature, which can hide other unsupported features in that unit, reported once the first feature is supported.

[cawd-translation-spec]: https://github.com/C-Sharp-V/CawdTranslation/tree/master/Doc/CAWD-TranslationLibrary-Specifications.md
