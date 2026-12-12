# SharpKind.Analyzers

Roslyn analysers for Holzmann's "Power of 10" rules, as far as they apply to C#, and for file paths.
Every rule is an error by default. Needs the .NET 10 SDK or later.

```xml
<PackageReference Include="SharpKind.Analyzers" PrivateAssets="all" />
```

## Rules

| ID | Rule | How it is checked |
|---|---|---|
| SK0001 | No recursion | Finds cycles in the project's call graph. Calls through interfaces, virtual methods and delegates are not followed. S907 must also be an error (no `goto`). |
| SK0002 | Every loop has a fixed upper bound | Allows `foreach`, a `for` loop with a bounded counter, and a loop meant to run until it is stopped. |
| SK0004 | Short functions | MA0051 must be an error, with at most 60 lines a method. |
| SK0005 | Two assertions per method on average | Counts `ThrowIf...` helpers, `if` statements that only throw, and Shouldly assertions. |
| SK0006 | Smallest scope | IDE0059, IDE0044, CA1051 and S1450 must be errors. |
| SK0007 | Check return values and parameters | IDE0058, CA1806 and CA1062 must be errors. |
| SK0008 | No conditional compilation | Reports each `#if` and `#elif`. |
| SK0009 | No unsafe code | Reports `AllowUnsafeBlocks`. |
| SK0010 | No warnings | Needs `TreatWarningsAsErrors`, `Nullable` set to `enable`, `AnalysisMode` set to `All` and `EnforceCodeStyleInBuild`. |
| SK0011 | Build file paths with `Path.Combine` | Reports joined strings that hold a directory separator. |

SK0001, SK0004, SK0006 and SK0007 rely on rules from Meziantou.Analyzer, SonarAnalyzer.CSharp and the
.NET SDK analysers. Add those packages too, or turn off the rules you do not want in `.editorconfig`:

```ini
dotnet_diagnostic.SK0005.severity = none
```

SK0004, SK0005, SK0006, SK0007, SK0009 and SK0010 report on the project, not on a line of a file, so
`.editorconfig` doesn't set their severity. The line above still works for SK0005, which stops its analyser
running, but other severities don't. Turn these rules off in the project file or `Directory.Build.props`:

```xml
<NoWarn>$(NoWarn);SK0009</NoWarn>
```
