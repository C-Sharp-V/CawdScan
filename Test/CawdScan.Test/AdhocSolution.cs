namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

// Builds a solution in memory, without MSBuild, to test the scan of projects with chosen sources and references.
internal sealed class AdhocSolution : IDisposable
{
    #region Properties
    public static string RootDirectory { get; } = Path.Combine(Path.GetTempPath(), "Root");

    public Solution Solution => Workspace.CurrentSolution;
    #endregion

    // The file of the project is <name>/<name>.csproj, and its source is <name>/<name>.cs. A name with a target framework in parentheses, such as M(net10.0), gives a project in the file of M.
    public ProjectId AddProject(string name, string source, params IEnumerable<ProjectId> references)
        => AddProject(name, GetFileName(name), source, OutputKind.DynamicallyLinkedLibrary, references);

    public ProjectId AddProject(string name, string assemblyName, string source, OutputKind outputKind, params IEnumerable<ProjectId> references)
    {
        ArgumentNullException.ThrowIfNull(references);

        ProjectId Id = ProjectId.CreateNewId(name);
        string FileName = GetFileName(name);
        ProjectInfo Info = ProjectInfo.Create(Id,
                                              VersionStamp.Default,
                                              name,
                                              assemblyName,
                                              LanguageNames.CSharp,
                                              filePath: Path.Combine(RootDirectory, FileName, $"{FileName}.csproj"),
                                              compilationOptions: new CSharpCompilationOptions(outputKind),
                                              projectReferences: references.Select(p => new ProjectReference(p)),
                                              metadataReferences: [CoreLibrary]);

        string DocumentName = $"{FileName}.cs";
        Solution NewSolution = Workspace.CurrentSolution.AddProject(Info).AddDocument(DocumentId.CreateNewId(Id), DocumentName, SourceText.From(source), filePath: Path.Combine(RootDirectory, FileName, DocumentName));
        _ = Workspace.TryApplyChanges(NewSolution);
        return Id;
    }

    public void AddDocument(ProjectId projectId, string fileName, string source)
    {
        string ProjectDirectory = Path.GetDirectoryName(Workspace.CurrentSolution.GetProject(projectId)?.FilePath) ?? RootDirectory;
        Solution NewSolution = Workspace.CurrentSolution.AddDocument(DocumentId.CreateNewId(projectId), fileName, SourceText.From(source), filePath: Path.Combine(ProjectDirectory, fileName));
        _ = Workspace.TryApplyChanges(NewSolution);
    }

    public void Dispose()
        => Workspace.Dispose();

    private static string GetFileName(string name)
    {
        int Start = name.IndexOf('(', StringComparison.Ordinal);
        return Start >= 0 ? name[..Start] : name;
    }

    private static readonly MetadataReference CoreLibrary = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
    private readonly AdhocWorkspace Workspace = new();
}
