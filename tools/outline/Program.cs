using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// What a class holds, without reading it whole:
//
//     dotnet run --project tools/outline -- PostedCards             every member and its lines, all partial files
//     dotnet run --project tools/outline -- PostedCards.PostAsync   the code of that member alone
//     dotnet run --project tools/outline -- ProjectSYNCS/Helpers/Core    the same for a file or a folder
//
// Several can be asked at once. A « - » marks a private member.
Console.OutputEncoding = new UTF8Encoding(false);
if (args.Length == 0) { Console.Error.WriteLine("Name a class, a class.member, a file or a folder."); return 1; }

var root = AppContext.BaseDirectory;
while (!Directory.Exists(Path.Combine(root, ".git")) && !File.Exists(Path.Combine(root, ".git")))
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("Not in the repository.");

var missing = 0;
foreach (var ask in args)
    if (!(Directory.Exists(ask) || File.Exists(ask) ? OutlinePath(ask) : OutlineName(ask)))
    {
        Console.Error.WriteLine($"Nothing called « {ask} ».");
        missing++;
    }
return missing == 0 ? 0 : 1;

bool OutlinePath(string path)
{
    var files = File.Exists(path) ? [path] : SourcesUnder(path).ToArray();
    foreach (var file in files) Print(file, TopTypes(Parse(file)));
    return files.Length > 0;
}

bool OutlineName(string ask)
{
    var parts = ask.Split('.');
    if (parts.Length > 2) return false;
    var declares = new Regex($@"\b(class|record|struct|interface|enum)\s+{Regex.Escape(parts[0])}\b");
    var found = false;
    var files = new[] { "ProjectSYNCS", "tests", "tools" }.SelectMany(d => SourcesUnder(Path.Combine(root, d)));
    foreach (var file in files.AsParallel().AsOrdered().Where(f => declares.IsMatch(File.ReadAllText(f))))
    {
        var types = Parse(file).DescendantNodes().OfType<BaseTypeDeclarationSyntax>()
            .Where(t => t.Identifier.Text == parts[0]).ToList();
        if (parts.Length == 1)
        {
            if (types.Count > 0) Print(file, types);
            found |= types.Count > 0;
            continue;
        }
        foreach (var member in types.SelectMany(Members).Where(m => Names(m).Contains(parts[1])))
        {
            PrintCode(file, member);
            found = true;
        }
    }
    return found;
}

IEnumerable<string> SourcesUnder(string folder) =>
    Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
        .Where(f => !Path.GetRelativePath(folder, f).Split('/', '\\').Any(p => p is "bin" or "obj" or "Migrations"))
        .Order(StringComparer.Ordinal);

static SyntaxNode Parse(string file) => CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();

static IEnumerable<MemberDeclarationSyntax> TopTypes(SyntaxNode tree) =>
    tree.DescendantNodes(n => n is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
        .Where(n => n is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax).Cast<MemberDeclarationSyntax>();

static IEnumerable<MemberDeclarationSyntax> Members(BaseTypeDeclarationSyntax type) => type switch
{
    TypeDeclarationSyntax t => t.Members,
    EnumDeclarationSyntax e => e.Members,
    _ => [],
};

static string[] Names(MemberDeclarationSyntax member) => member switch
{
    BaseFieldDeclarationSyntax f => f.Declaration.Variables.Select(v => v.Identifier.Text).ToArray(),
    MethodDeclarationSyntax m => [m.Identifier.Text],
    PropertyDeclarationSyntax p => [p.Identifier.Text],
    EventDeclarationSyntax e => [e.Identifier.Text],
    ConstructorDeclarationSyntax c => [c.Identifier.Text],
    BaseTypeDeclarationSyntax t => [t.Identifier.Text],
    DelegateDeclarationSyntax d => [d.Identifier.Text],
    EnumMemberDeclarationSyntax v => [v.Identifier.Text],
    IndexerDeclarationSyntax => ["this"],
    OperatorDeclarationSyntax o => ["operator" + o.OperatorToken.Text],
    ConversionOperatorDeclarationSyntax => ["operator"],
    _ => [],
};

void Print(string file, IEnumerable<MemberDeclarationSyntax> types)
{
    Console.WriteLine($"{Path.GetRelativePath(root, Path.GetFullPath(file)).Replace('\\', '/')} ({File.ReadLines(file).Count()} lines)");
    foreach (var type in types) PrintMember(type, "  ");
}

void PrintMember(MemberDeclarationSyntax member, string indent)
{
    Console.WriteLine($"{indent}{Lines(member)} {Signature(member)}");
    if (member is not TypeDeclarationSyntax type) return;
    // Fields and one-line properties go together on one line: their names are what tells them apart.
    var small = type.Members.Where(IsSmall).ToList();
    if (small.Count > 0) Console.WriteLine($"{indent}  holds {string.Join(", ", small.SelectMany(Names))}");
    foreach (var m in type.Members.Where(m => !IsSmall(m))) PrintMember(m, indent + "  ");
}

static bool IsSmall(MemberDeclarationSyntax m) =>
    m is BaseFieldDeclarationSyntax or PropertyDeclarationSyntax && Span(m) is var (first, last) && last - first < 3;

static string Signature(MemberDeclarationSyntax member)
{
    var text = member switch
    {
        MethodDeclarationSyntax m => $"{m.ReturnType} {m.Identifier}{m.TypeParameterList}{m.ParameterList}",
        ConstructorDeclarationSyntax c => $"{c.Identifier}{c.ParameterList}",
        TypeDeclarationSyntax t => $"{t.Keyword} {t.Identifier}{t.TypeParameterList}{t.ParameterList} {t.BaseList}",
        EnumDeclarationSyntax e => $"enum {e.Identifier} {{ {string.Join(", ", e.Members.Select(v => v.Identifier.Text))} }}",
        PropertyDeclarationSyntax p => $"{p.Type} {p.Identifier}",
        BaseFieldDeclarationSyntax f => $"{f.Declaration.Type} {string.Join(", ", Names(f))}",
        _ => string.Join(' ', Names(member)),
    };
    text = Regex.Replace(text, @"\s+", " ").Trim();
    var hidden = member.Parent is TypeDeclarationSyntax and not InterfaceDeclarationSyntax
        && !member.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword) || m.IsKind(SyntaxKind.InternalKeyword) || m.IsKind(SyntaxKind.ProtectedKeyword));
    return (hidden ? "- " : "") + (text.Length > 200 ? text[..199] + "…" : text);
}

void PrintCode(string file, MemberDeclarationSyntax member)
{
    var lines = File.ReadAllLines(file);
    // The comment above a member is part of it: it says why.
    var (first, last) = Span(member);
    while (first > 1 && lines[first - 2].TrimStart().StartsWith("//")) first--;
    Console.WriteLine($"{Path.GetRelativePath(root, file).Replace('\\', '/')}:{first}-{last}");
    for (var i = first; i <= last; i++) Console.WriteLine($"{i}\t{lines[i - 1]}");
}

static (int First, int Last) Span(SyntaxNode node)
{
    var span = node.GetLocation().GetLineSpan();
    return (span.StartLinePosition.Line + 1, span.EndLinePosition.Line + 1);
}

static string Lines(SyntaxNode node) => Span(node) is var (first, last) && first == last ? $"{first}" : $"{first}-{last}";
