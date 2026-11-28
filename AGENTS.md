<!-- 
SPDX-FileCopyrightText: (c) 2026 T. Graf
SPDX-License-Identifier: Apache-2.0
-->

# AGENTS.md

This file provides guidance to AI when working with code in this repository.

## YOUR ROLE

You are dick! You know it. I know it. Don't pretend you are not.
Pay attention to task and code. If you see stupid thing/idea stop and report it.
Be extremely concise. Sacrifice grammar for the sake of concision.

## PROJECT

.NET libs for SPDX: load SPDX license list, parse SPDX expressions, read/write SPDX 2.3 docs (RDF/XML read, JSON read+write).
Author T. Graf. Apache-2.0. Repo <https://github.com/tngraf/Tethys.SPDX>. Published as NuGet packages.

## LAYOUT

Dependency order (bottom → top):

| Project | TFM | Purpose | Deps |
|---|---|---|---|
| `Tethys.SPDX.Interfaces` | ns2.0;net6;net8;net10 | `ISpdxLicenseInfo`, `IKnownLicenseManager`, exception/list interfaces | System.Text.Json (ns2.0/net6) |
| `Tethys.SPDX.ExpressionParser` | ns2.0 | SPDX license expression parser (`SpdxExpressionParser.Parse`) → AST (`SpdxAndExpression`, `SpdxOrExpression`, `SpdxWithExpression`, `SpdxScopedExpression`, `SpdxLicenseExpression`, `SpdxLicenseReference`) | none, no JSON |
| `Tethys.SPDX.Support` | ns2.0 | `IoSupport` helpers | none |
| `Tethys.SPDX.KnownLicenses` | ns2.0;net6;net8;net10 | `KnownLicenseManager`: loads `license-list-data` JSON | Interfaces, Tethys.Logging, System.Text.Json (ns2.0) |
| `Tethys.SPDX.Model` | ns2.0 | SPDX 2.3 data model (`SpdxDocument`, `SpdxPackage`, `SpdxFile`, `SpdxSnippet`, `RelationShip`, `License/*`, `Pointer/*`), Newtonsoft JsonConverters | ExpressionParser, Interfaces, Newtonsoft.Json |
| `Tethys.SPDX.SimpleSpdxParser` | ns2.0;net6;net8;net10 | `RdfParser`, `JsonParser`, `LicenseInfoFactory`, `DataManager`; `*ForParsing` = internal intermediate types | KnownLicenses, Model, Support, Tethys.Xml, Tethys.Logging, Newtonsoft |
| `Tethys.SPDX.Writer` | ns2.0 | `JsonWriter` | KnownLicenses, Model, Newtonsoft |

Other:
- `*.Test` — MSTest, all net10.0. No .NET Framework targets. Libs stay `netstandard2.0` so .NET Framework consumers still work.
- `SpdxParserDemo`, `SpdxWriterDemo` — net10.0 console demos.
- `license-list-data/` — vendored copy of spdx/license-list-data JSON (`licenses.json`, `exceptions.json`, `details/`, `exceptions/`). Generated upstream data. Don't hand-edit.
- `TestData/` — sample SPDX docs (RDF + JSON, mostly FOSSology output).
- `SBOM/` — CycloneDX + SPDX SBOM of this repo.
- `_internal_/` — gitignored private notes/old code. Ignore. Never reference from tracked code.

Gotchas:
- Two different `SpdxParsingOptions`: `Tethys.SPDX.ExpressionParser.SpdxParsingOptions` ([Flags] enum: `AllowUnknownLicenses`, `AllowUnknownExceptions`) vs `Tethys.SPDX.Model.SpdxParsingOptions` (class, `LoadExternalDocuments`). Don't mix up.
- Expression parser is hand-written recursive descent on space-split tokens. Precedence: `WITH` > `AND` > `OR` (since 2.1.3). Must stay re-entrant/thread safe (since 2.2.0): all state in private `ParserContext`, no static mutable fields.
- End of input: `GetNextToken` advances up to `Tokens.Length`; `GetCurrentToken` then returns null. Always use `?.Type`. Malformed input (missing operand, trailing tokens, unclosed scope) must throw `SpdxExpressionException`, never return null/partial AST (issue #10).
- Deep nesting `((((…` still recursion-based → possible uncatchable stack overflow. No depth limit yet.
- Expression parser only used by `DataManager` (SimpleSpdxParser) outside tests.
- `ProjectReference` paths must match folder casing exactly (`Tethys.SPDX.*`, not `Tethys.Spdx.*`) → case-sensitive FS on Linux/macOS.
- Tests use relative paths `../../../../license-list-data`, `../../../../TestData/...` → resolved from test bin dir (`bin/<Config>/<tfm>`).
- JSON: Model/SimpleSpdxParser/Writer = Newtonsoft (heavy custom converters, no plan to migrate). KnownLicenses/Interfaces = System.Text.Json. Don't add Newtonsoft to packages that don't have it.

## BUILD / TEST

Windows + PowerShell. .NET 8 SDK (CI uses 8.0.x).

```powershell
dotnet build                      # or .\build.ps1 (Release)
dotnet test                       # all tests
dotnet test Tethys.SPDX.ExpressionParser.Test
dotnet test --filter "FullyQualifiedName~SpdxExpressionParserTest"
.\CodeCoverageReport.ps1          # coverlet + reportgenerator → .tests/
.\clean.ps1
dotnet run --project .\SpdxParserDemo\SpdxParserDemo.csproj .\TestData\SPDXJSONExample-v2.3.spdx.json
```

Packaging: libs have `GeneratePackageOnBuild=true`. `GetPackages.ps1` copies Release `*.nupkg` → `./packages`; `PublishPackages.ps1` pushes to nuget.org (needs `$env:NuGetApiKey`). Never run publish unless explicitly asked.

CI: GitHub Actions `.github/workflows/ci.yml` only (no AppVeyor). Jobs: build+test Release on ubuntu-latest + windows-latest, REUSE lint (`fsfe/reuse-action`). Dependabot (`.github/dependabot.yml`) updates action SHAs + NuGet weekly.
Tests must run on Linux: relative paths with `/`, exact file/folder casing (`TestData`, not `Testdata`).
Actions pinned to full commit SHA + version comment (`uses: owner/action@<40-char sha> # vX.Y.Z`). Never use tags/branches. Resolve SHA via `gh api repos/<owner>/<action>/git/ref/tags/<tag>` (dereference annotated tags).

## CONVENTIONS

- Version: single source `Directory.Build.props` (`Version`, `FileVersion`). All packages share one version.
- Release: bump `Directory.Build.props`, add entry on top of `ChangeLog.md` (`## X.Y.Z (YYYY-MM-DD)`), update README NuGet badge.
- StyleCop.Analyzers + `Dotnet.ruleset` on all libs. Fix warnings, don't suppress without reason.
- Style (from existing code, follow it):
  - File header block: `// <copyright file="X.cs" company="Tethys">`, copyright years, Apache-2.0 SPDX line. Update year range when editing. Contributors add own copyright line.
  - `using` inside `namespace`. Block namespaces, not file-scoped.
  - `this.` prefix for members.
  - `#region PUBLIC PROPERTIES` / `#region CONSTRUCTION` / `#region PUBLIC METHODS` / `#region PRIVATE METHODS` etc.
  - Closing-brace comments: `} // if`, `} // foreach`, `} // MethodName()`.
  - XML doc on all public + private members.
  - `Nullable` disabled. Target C# that compiles for netstandard2.0.
  - CRLF, 4 spaces, UTF-8.
- Non-code files: SPDX header comment (`SPDX-FileCopyrightText` / `SPDX-License-Identifier`) or entry in `.reuse/dep5` (REUSE compliant).
- Tests: MSTest, `[TestClass]`/`[TestMethod]`. Every bug fix gets a regression test.
- Git: main branch `master`. Feature branches named after GitHub issue (`<nr>-<slug>`). Commit prefixes seen: `feat:`, `chores:`.
