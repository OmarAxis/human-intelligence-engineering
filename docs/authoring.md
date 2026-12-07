# Create and share curriculum

**Curriculum studio** is available from the top of the reader. Open **Help** there for an offline authoring guide.

| Starting material | Action | Result |
| --- | --- | --- |
| An existing `.hiepack` or interactive `.json` | **Import curriculum file** | Validated lessons become available in the library. |
| A Word `.docx` or PDF with selectable text | **Import document** | An editable lesson outline with source passages. Review the objective, exercises and answers, then publish. |
| A new idea | **New draft** or **Generate with AI** | A local draft you can edit, preview and publish. |

Use **Word template** for a structured starting document. Scanned, image-only PDFs require text extraction before import. **Publish to library** installs a local edition. **Export pack** creates a file another learner can import.

## Make a data-driven activity

Copy the [English book swap](../Content/Examples/book-swap-en.json) or [Arabic book swap](../Content/Examples/book-swap-ar.json). Give your new pack its own ID and title, set the age and field, and change the prompts and rules. Try an incorrect answer, revise it and complete the lesson before sharing. The [format reference](../Content/Examples/Activity-format.md) describes IDs, budgets, valid predictions and edition handling.

## Generate a bilingual lesson

Choose **Generate with AI**, then **Bilingual interactive lesson**. Select a learner age and knowledge field, write a learning goal, and configure a provider and model. The builder supports OpenAI, Anthropic and a local LM Studio endpoint for this workflow. A cloud provider needs a working credential and may charge for requests. A local endpoint needs a compatible model running on the same PC. Never put credentials in lesson files or GitHub issues.

Preview both language editions. Check reading level, the Arabic wording, each correct answer and what happens after a wrong one. Import both when satisfied. An already imported lesson can run after disconnecting the generation provider. Use a higher edition number for revisions so saved work stays attached to the original edition.
