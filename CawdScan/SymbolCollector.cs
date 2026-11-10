namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Gets what the check of a project needs from its compilation.
/// </summary>
internal static class SymbolCollector
{
    /// <summary>
    /// Gets the named types declared in a compilation, including nested types at any depth.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The types, except the types of extension blocks, which the library translates through their implementation methods.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="compilation"/> is <see langword="null"/>.</exception>
    public static List<ISymbol> GetDeclaredTypes(Compilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        List<ISymbol> SymbolList = [];
        AddTypes(compilation.Assembly.GlobalNamespace, SymbolList);
        return SymbolList;
    }

    /// <summary>
    /// Checks whether a compilation has top-level statements.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns><see langword="true"/> if one of the syntax trees of the compilation contains a global statement; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="compilation"/> is <see langword="null"/>.</exception>
    public static bool HasTopLevelStatements(Compilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        return compilation.SyntaxTrees.Any(p => p.GetCompilationUnitRoot().Members.OfType<GlobalStatementSyntax>().Any());
    }

    private static void AddTypes(INamespaceOrTypeSymbol container, List<ISymbol> symbolList)
    {
        foreach (INamespaceOrTypeSymbol Member in container.GetMembers().OfType<INamespaceOrTypeSymbol>())
        {
            if (Member is INamedTypeSymbol Type)
            {
                if (Type.IsExtension)
                    continue;

                symbolList.Add(Type);
            }

            AddTypes(Member, symbolList);
        }
    }
}
