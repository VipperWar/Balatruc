---
name: change-documentation
description: Document code, asset, configuration, or content changes in a Markdown file before finishing the task or creating a commit. Use when a change is made in a repository and the user expects a traceable summary of what changed.
metadata:
  short-description: Document changes before commits
---

# Change documentation

Whenever you change a repository, create or update a Markdown changelog before the task is considered complete or before creating a commit.

## Workflow

1. Inspect the repository's existing documentation conventions. Prefer an existing changelog or documentation folder when one is clearly established.
2. Create or update one focused `.md` file. Do not create duplicate documents if an appropriate changelog already exists.
3. Document only the changes made in the current task:
   - date or commit context when useful;
   - files or systems affected;
   - behavior added, changed, or fixed;
   - tests or validation performed;
   - known limitations and the next relevant step.
4. Keep the document factual and concise. Do not claim tests passed if they were not run; record environment limitations such as missing SDKs or unavailable Unity execution.
5. Before committing, verify that the Markdown file is included in the same change and that its links and paths point to the repository's actual files.
6. If the user explicitly asks for no documentation, follow that request for the current task. Otherwise, documentation is required before committing.

## Commit gate

Do not create a commit until one of these is true:

- a relevant existing Markdown document was updated; or
- a new focused Markdown document was created.

Even a small change must be recorded briefly. Only skip the documentation when the user explicitly overrides this skill for the current task.
