# How the app works

The desktop application is C# and WPF on the Windows .NET Framework. Source files in `src/` form a single executable. The app loads built-in curriculum from `Content/` and user imports and progress from the local learning directory.

| Entry point | Responsibility |
| --- | --- |
| `Program.cs`, `Window.cs`, `LearningDesk.cs`, `Languages.cs`, `HelpGuide.cs` | Startup, navigation, local help, first visit, resume, language and layout direction |
| `Library.cs`, `Packs.cs`, `InteractiveRules.cs`, `InteractiveBoard.cs` | Discover editions, validate rules, render activities and record decisions |
| `StartingTest.cs`, `Pathways.cs`, `CourseDecision.cs` | Starting recommendations, School Fair routes and final decisions |
| `Core.cs` | Local journal, atomic writes, previous-save recovery and baseline simulation |
| `Studio.cs`, `Documents.cs`, `Generation.cs`, `BilingualGeneration.cs` | Import, author, preview, generate and publish curriculum |

## Data flow

1. The desk looks up the journal bookmark in the available catalog. It offers a first lesson when there is no matching bookmark.
2. An activity reads its authored prompt and rules. The learner's choice updates the edition-specific journal entry. A saved simulation can resume at the same step.
3. An author imports structured data or maps a document into an outline. Validation checks the manifest, referenced assets, activity structure and rule consistency before a pack becomes available.
4. AI-assisted authoring sends the generation request to the configured provider. A draft can be reviewed before publication. The reader subsequently loads the pack locally.

A `.hiepack` is a ZIP with a manifest, `lessons.json`, source passages and optional assets. The manifest hashes detect inconsistent content. They do not establish the author's identity. A different rule kind requires a registered renderer. New lessons composed of existing rules are data updates.

The repository contains synthetic test fixtures, including example journals for migration checks. Real progress, reflections, provider credentials and personal author drafts belong on the user's PC.
