; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 3.0.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
SK0001 | Reliability | Error | Do not use recursion
SK0002 | Reliability | Error | Give every loop a fixed upper bound
SK0004 | Reliability | Error | Keep every function short
SK0005 | Reliability | Error | Use at least two assertions per method on average
SK0006 | Reliability | Error | Declare data at the smallest scope
SK0007 | Reliability | Error | Check return values and parameters
SK0008 | Reliability | Error | Do not use conditional compilation
SK0009 | Reliability | Error | Do not allow unsafe code
SK0010 | Reliability | Error | Build with no warnings
SK0011 | Portability | Error | Build file paths with Path.Combine
