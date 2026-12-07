# Publish an update on GitHub

The public repository contains source and curriculum. A tagged GitHub Release carries the downloadable Windows installer.

1. Make changes on a branch, update documentation and verify English and Arabic journeys. Keep example data separate from personal journals or drafts.
2. For a reader update, set the assembly version in `src/Program.cs` and the product version in `setup.iss`. Curriculum-only changes can instead be distributed as a new pack edition.
3. Merge the reviewed changes. From a clean checkout of that commit, run `.\build.ps1` and the test command in [the contributing guide](../CONTRIBUTING.md). Install the resulting executable on a test PC and try a first visit and an existing journal.
4. On GitHub, open **Releases**, choose **Draft a new release**, create a version tag on the tested commit, describe the changes and attach `release/Human-Intelligence-Setup.exe`. Keep that filename so the README download link continues to work. Add a SHA-256 checksum for the installer.
5. Publish the release, then open its public download link and verify the downloaded file matches that checksum. Keep unverified provider, usability or clean-machine results distinct from completed checks.

The MIT license covers the original software and documentation. Preserve the third-party notices when redistributing the PDF library. Include only curriculum and media you have rights to distribute.
