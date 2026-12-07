# Third-party notices

The MIT license at the repository root covers the original reader, authoring tools, documentation and original curriculum supplied by this project. Materials imported by a learner retain their own terms.

## PDF support

The project includes a Windows x64 PDFium binary for extracting text from PDFs. The build is identified in [version.json](vendor/pdfium/version.json). The binary and its dependencies retain their upstream licenses. The complete supplied [license notices](vendor/pdfium/BUILD_LICENSES/) accompany the source and installer. The installer places them under `Licenses/PDFium`. The upstream binaries are maintained by [bblanchon/pdfium-binaries](https://github.com/bblanchon/pdfium-binaries).

## Narration and artwork

The public release contains WAV recordings of original English and Arabic lesson scripts, rendered with the built-in voices of [eSpeak NG](https://github.com/espeak-ng/espeak-ng). Only rendered recordings ship in the public installer. The optional maintainer script documents how to recreate them. The bicycle and book swap posters are AI-generated illustrations for this project. The four-tile mark and diagram artwork were created for the reader.

## Build tools

Windows, .NET Framework and Inno Setup are external build or runtime tools with their own licenses. The repository does not distribute their installers.
