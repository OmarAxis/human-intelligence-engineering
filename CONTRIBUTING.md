# Build, test and contribute

Use a 64-bit Windows 10 or 11 PC with Windows PowerShell and .NET Framework 4.8. The build uses the system Framework64 C# compiler and WPF assemblies. Inno Setup 6 is required to package an installer. Python is optional for maintainers editing the curriculum generation tools.

## Run the application from source

```powershell
git clone https://github.com/OmarAxis/human-intelligence-engineering.git
cd human-intelligence-engineering
.\build.ps1 -AppOnly
.\build\HumanIntelligence.exe
```

To make an installer, run `.\build.ps1`. If Inno Setup is installed in a custom location, pass `-InnoCompiler` and the full path to `ISCC.exe`. The installer appears at `release\Human-Intelligence-Setup.exe`. Built-in curriculum and PDFium are included in the checkout.

## Verify changes

From the repository root, run the following in PowerShell. Tests launch native windows offscreen, use isolated learning folders and suppress narration playback.

```powershell
$checks = Join-Path $env:TEMP 'hie-checks'
New-Item -ItemType Directory -Force $checks | Out-Null
.\tests\run.ps1 -InstalledFolder (Resolve-Path .\build).Path -TestFolder $checks -DeskOnly
```

Omit `-DeskOnly` for the full suite. `-InteractiveOnly` exercises curriculum imports, rules and bilingual generation with simulated provider responses. A live provider run is separate and requires an explicitly configured model. The clean Windows Sandbox procedure in `tests/clean-windows.ps1` is optional.

## Make a contribution

Open an issue describing the learner, their goal, what happened and what you expected. For a lesson, include its language, age group, learning objective and answer rationale. For a UI change, include a screenshot made with synthetic learning data. Avoid sharing API keys or a personal learning journal.

Create a topic branch and open a pull request. Describe the user-facing change, affected languages and checks you ran. Keep existing pack and lesson IDs stable for saved progress. Use a new edition for revised published material. Contributions should be yours to share under the project's MIT license or clearly identify compatible third-party material and its notices.

Maintainers can follow the [release checklist](docs/releases.md). A [first-use review](docs/first-use-review.md) is available for observing learners.
