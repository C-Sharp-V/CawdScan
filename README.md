# Contract Analysis With Dafny - Scanner

[![Build status](https://ci.appveyor.com/api/projects/status/lsaxhhr06jaucypo?svg=true)](https://ci.appveyor.com/project/dlebansais/cawdscan)
[![codecov](https://codecov.io/gh/C-Sharp-V/CawdScan/graph/badge.svg?token=E6GWMGVH54)](https://codecov.io/gh/C-Sharp-V/CawdScan)
[![CodeFactor](https://www.codefactor.io/repository/github/c-sharp-v/cawdscan/badge)](https://www.codefactor.io/repository/github/c-sharp-v/cawdscan)
[![NuGet](https://img.shields.io/nuget/v/C-Sharp-V.CawdScan.svg)](https://www.nuget.org/packages/C-Sharp-V.CawdScan)

`cawdscan` is a console application distributed as a dotnet tool. Use this tool to quickly check whether a project or solution is supported by the CAWD toolchain.

It supports Windows, Linux and macOS platforms on x64 only.

## Setup

Install `cawdscan` with dotnet:

```
dotnet tool install --global C-Sharp-V.CawdScan
```

To uninstall, run the same command but with `uninstall`.

## Usage

```
cawdscan [options] <path>
```

where `<path>` is the path to a `.csproj`, `.sln` or `.slnx` file.

### Options

The only option, `--generate-resources`, tells the scanner to generate the classes from `.resx` files. Without it the scanner might report errors related to missing resources.

### Result

If the project or solution is supported, the scanner lists each project, including the projects it depends on:

```
C:\Demo>cawdscan Demo.slnx
Bank/Bank.csproj:
  Supported.
Calendar/Calendar.csproj:
  Supported.
Sensor/Sensor.csproj:
  Supported.
```

If the code contains the `<unverified>` tag, the scanner lists all locations and the reason each one is excluded from verification:

```
C:\DataModel>cawdscan DataModel.csproj
DataModel.csproj:
  (net10.0) Supported, 1 excluded.
      EnumJsonConverter.cs(12,23): CSharpV.Models.EnumJsonConverter<TEnum>: Only called by the System.Text.Json source generator or through reflection.
  (netstandard2.0) Supported, 1 excluded.
      EnumJsonConverter.cs(12,23): CSharpV.Models.EnumJsonConverter<TEnum>: Only called by the System.Text.Json source generator or through reflection.
```

Each target framework is scanned separately.

If the code contains unsupported features, these are listed one by one, with a summary at the end:

```
C:\CawdCompiler>cawdscan CawdCompiler.csproj
CawdCompiler.csproj:
  Not Supported: 38 features.
      BusyNotifier.cs(97,19): CAWD6003: The task type System.Threading.Tasks.Task? is only supported as the return type of a method, or as the type of a task variable.
      BusyNotifier.cs(35,37): CAWD4014: The argument HasBeatFlag of the parameter location1 is not a local variable, a ref or out parameter, a declaration or a discard.
      ...
      CAWD1002: The member CSharpV.Cawd.Interface.CompilerLifeCycle.CreateCompilerMutex(out bool) has no source, and is not declared in the CAWD framework.
Unsupported features:
  18 CAWD1002
  13 CAWD6003
   2 CAWD6004
   1 CAWD1019
   1 CAWD2005
   1 CAWD4014
   1 CAWD5009
   1 CAWD5014
```

To understand each code, check out the [Unsupported Feature Codes](https://github.com/C-Sharp-V/CawdTranslation/blob/master/Doc/CAWD-TranslationLibrary-Specifications.md#unsupported-feature-codes) section.
