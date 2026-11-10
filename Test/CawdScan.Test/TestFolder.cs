namespace CSharpV.Cawd.Scan.Test;

using System;
using System.IO;

internal sealed class TestFolder : IDisposable
{
    #region Properties
    public string Root { get; } = CreateRoot();
    #endregion

    public string GetPath(string relativePath)
        => Path.Combine(Root, relativePath);

    public string WriteText(string relativePath, string content)
    {
        string FilePath = GetPath(relativePath);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(FilePath) ?? Root);
        File.WriteAllText(FilePath, content);
        return FilePath;
    }

    public void CopyFrom(string sourceDirectory)
    {
        foreach (string SourcePath in Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            string TargetPath = GetPath(Path.GetRelativePath(sourceDirectory, SourcePath));
            _ = Directory.CreateDirectory(Path.GetDirectoryName(TargetPath) ?? Root);
            File.Copy(SourcePath, TargetPath);
        }
    }

    public void Dispose()
    {
        foreach (string FilePath in Directory.GetFiles(Root, "*", SearchOption.AllDirectories))
            File.SetAttributes(FilePath, FileAttributes.Normal);

        Directory.Delete(Root, recursive: true);
    }

    private static string CreateRoot()
    {
        string RootPath = Path.Combine(Path.GetTempPath(), "CawdScan.Test", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(RootPath);
        return RootPath;
    }
}
