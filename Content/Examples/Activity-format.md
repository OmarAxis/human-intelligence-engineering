# Author an interactive lesson

Copy [the English book swap](book-swap-en.json) or [the Arabic book swap](book-swap-ar.json). Each file is a complete, playable lesson for ages 9 to 12. Keep it as UTF-8 JSON. In the desktop reader, open **Curriculum studio**, choose **Import curriculum file**, then **Return to library**. Use the age and lesson language filters to find the lesson.

## Define the lesson

Use `hie.interactive/1` for `format`. Set a distinct pack `id` for each language, an integer `edition` starting at 1, a learner-facing `title`, and `language` set to `en` or `ar`. Use these exact catalog values in either language.

| Field | Choices |
| --- | --- |
| age | 5 to 8, 9 to 12, 13 to 15, 16 to 18, University and adult, All learners |
| domain | Thinking Sciences, Systems Sciences, Decision Sciences, Fundamental Sciences, Human Sciences, Innovation and Futures |

Each entry in `lessons` needs an `id`, `title`, `objective` and ordered `activities`. Each activity needs an `id`, a learner-facing `prompt` and one `rule` object. IDs use lowercase ASCII letters, digits, underscores or hyphens, start with a letter or digit, and are at most 71 characters long. Lesson IDs must be unique in the pack and activity IDs must be unique within the lesson. A file can contain 1 to 40 lessons with 1 to 40 activities each, up to 1,000,000 bytes total.

## Choose an interaction

Every rule includes a `kind`, `retry` feedback and `success` feedback. Write the prompt, labels, units and feedback in the lesson language. Include enough information in the prompt or visible labels for the learner to reason out the answer.

| Kind | Data | What the learner does |
| --- | --- | --- |
| `sort` | Supply 2 to 8 `groups` with distinct IDs and labels, and 2 to 24 `items` with distinct labels. Set each item's `group` to its destination ID. | Assigns each item, checks the result and can revise. |
| `allocate` | Specify a `unit`, an integer `budget` from 1 to 60, and 2 to 8 groups with distinct IDs and labels. Give each group a nonnegative integer `target`. Targets must add up to the budget. | Adds and returns units until the allocation meets the target for every group. |
| `predict` | Specify a `unit`, integer `start`, and 1 to 12 ordered `steps`, each with a `label` and signed integer `change`. Counts must stay between 0 and 10,000. Supply 2 to 8 distinct integer `options` in this range, including the final count. | Predicts, runs the steps and compares the outcome with the original prediction. |

The reader checks the rules before adding the lesson to the library. Reimporting identical curriculum reuses the edition. To change a published lesson, increase `edition` and keep the pack ID. Earlier work stays with its original edition. Use a new pack ID to create an independent curriculum. To revise a pack in the desktop editor, choose **Edit a published pack**, then **Edit activity** and change **Interaction rules (JSON)**. Use **Publish to library** to make the revision available.

These three interaction types run entirely inside the reader. You can combine them, change the data or write new lessons without rebuilding the application. A new kind of interaction, such as drawing on a canvas, needs a reader update.
