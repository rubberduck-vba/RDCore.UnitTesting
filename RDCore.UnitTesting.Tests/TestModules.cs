using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model;
using RDCore.SDK.Model.AST;
using RDCore.SDK.Model.AST.Abstract;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.SDK.Model.AST.Expressions;
using RDCore.SDK.Model.AST.Statements;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Model.Values.Intrinsic;
using RDCore.SDK.Workspace.Forms;

namespace RDCore.UnitTesting.Tests;

// a standard module's parse, built as the parser builds it, line by line: each annotation inside the comment line that holds it, each parameter and each
// statement a child of its procedure. A member annotation binds to the procedure on the line right below its comment lines; a module annotation is any
// annotation written before the first procedure.
internal sealed class TestModules
{
    public static readonly Uri File = new("file:///c:/tests/MathTests.bas");

    private readonly List<SyntaxNode> _members = [];
    private readonly List<SyntaxNode> _trivia = [];
    private int _line;
    private int _id;

    // a comment line holding one annotation, on the next line.
    public TestModules Annotate(string name, params SyntaxNode[] arguments) => AnnotateWritten(name, arguments);

    // the same, with what else the parser says of the line: whether the arguments are in parentheses, and whether text is left over after them.
    public TestModules AnnotateWritten(string name, SyntaxNode[] arguments, bool parentheses = false, bool textAfter = false)
    {
        _trivia.Add(new CommentTriviaNode(Id(), Lines(_line, _line), $"'@{name}"));
        var line = Lines(_line, _line);
        _trivia.Add(new AnnotationTriviaNode(Id(), line, name, [.. arguments.Select(argument => argument with { SourceLocation = line })])
        {
            HasParentheses = parentheses,
            Leftover = textAfter ? new AnnotationLeftover(line.Range) : null,
        });
        _line++;
        return this;
    }

    // a line with no annotation above the next procedure: a member annotation above it binds to nothing.
    public TestModules Blank()
    {
        _line++;
        return this;
    }

    // the access keyword the next procedure is declared with, Public unless given; Implicit is a header with none.
    public TestModules Declared(AccessModifier access)
    {
        _access = access;
        return this;
    }

    private AccessModifier _access = AccessModifier.Public;

    // a procedure on the next lines: its header, from column 0 with its access keyword, a line for each statement, its End line.
    public TestModules Procedure(string name, MemberKind kind = MemberKind.Procedure, ParameterDeclarationNode[]? parameters = null,
        params Func<SourceLocation, SyntaxNode>[] statements)
    {
        var first = _line;
        var body = statements.Select((statement, index) => statement(Lines(first + 1 + index, first + 1 + index))).ToArray();
        _line += statements.Length + 2;
        var at = (_access is AccessModifier.Implicit ? 0 : _access.ToString().Length + 1) + "Sub ".Length;
        _members.Add(new MemberDeclarationNode(Id(), Lines(first, _line - 1), [.. parameters ?? [], .. body], name, kind, _access,
            NameRange: new SourceRange(first, at, first, at + name.Length)));
        _access = AccessModifier.Public;
        return this;
    }

    // the module of a form, whose file has a designer: a class module, never a test module.
    public bool IsForm { get; init; }

    public ModuleParseResult Parse => new()
    {
        SyntaxTree = new ModuleNode(Id(), Lines(0, _line), [.. _members]),
        Trivia = [.. _trivia],
        Designer = IsForm ? new FormDescriptor("UserForm1", FormDesignerKind.MSForms, new FormControlClass("MSForms", "UserForm"),
            new Dictionary<string, string>(), []) : null,
    };

    // the kind of module the language server says it is; the context reads it from the parse when it does not say.
    public ModuleType? Kind { get; init; }

    public ModuleAnalysisContext Context => Kind is { } kind ? new(File, Parse, null) { ModuleKind = kind } : new(File, Parse, null);

    public static ParameterDeclarationNode Parameter(string name, bool optional = false, bool paramArray = false)
        => new(Next(), Lines(0, 0), name, IsOptional: optional, IsParamArray: paramArray);

    public static SyntaxNode Number(int value) => new LiteralExpressionNode(Next(), Lines(0, 0), new VBIntegerValue((short)value));

    public static SyntaxNode Text(string value) => new LiteralExpressionNode(Next(), Lines(0, 0), new VBStringValue(value));

    public static SyntaxNode Name(string name) => new SimpleNameExpressionNode(Next(), Lines(0, 0), name);

    public static Func<SourceLocation, SyntaxNode> OnErrorGoTo(SyntaxNode label)
        => location => new OnErrorGoToStatementNode(Next(), location, (ExpressionNode)label);

    public static Func<SourceLocation, SyntaxNode> OnErrorResumeNext => location => new OnErrorResumeStatementNode(Next(), location);

    // an If block on the statement's line, whose body is that statement.
    public static Func<SourceLocation, SyntaxNode> InAnIfBlock(Func<SourceLocation, SyntaxNode> statement)
        => location => new IfBlockStatementNode(Next(), location, (ExpressionNode)Name("Ready"), new StatementBlock([statement(location)]), [], null);

    // an argument left out before a written one: the gap of '@TestCase 1, , 3.
    public static SyntaxNode LeftOut() => new MissingArgumentNode(Next(), Lines(0, 0));

    public static SyntaxNode Times(int left, int right)
        => new VBBinaryOperatorExpressionNode("*", Next(), Lines(0, 0), (ExpressionNode)Number(left), (ExpressionNode)Number(right));

    public static SyntaxNode Negative(int value) => new VBUnaryOperatorExpressionNode("-", Next(), Lines(0, 0), [Number(value)]);

    // the analyzer's findings, each as its code and the line it is reported at.
    public static (string Code, int Line)[] Findings(IModuleAnalyzer analyzer, TestModules module)
        => [.. analyzer.Analyze(module.Context).Select(finding => (finding.Code.ToString(), finding.Range.Start.Line))];

    private static int _next;

    private SyntaxNodeId Id() => new(File.ToString(), [++_id]);

    // the nodes made outside a module, which a module's own count does not number: numbered from a million up, apart from the module's.
    private static SyntaxNodeId Next() => new(File.ToString(), [1_000_000 + Interlocked.Increment(ref _next)]);

    private static SourceLocation Lines(int first, int last) => new() { Uri = File, Range = new SourceRange(first, 0, last, 40) };
}
