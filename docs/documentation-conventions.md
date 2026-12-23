---
title: "Documentation conventions"
description: "Rules for the format, frontmatter, index, and paths of the documents in docs."
---

# Documentation conventions

These rules apply to the files under `docs/`. They do not apply to the rule descriptions in `analyzers/rspec/`.

## Format

- Write the documents in Markdown (`*.md`).
- Write each paragraph and each list item on one line.

## Frontmatter

Start each new Markdown document with YAML frontmatter:

```yaml
---
title: "<Document title>"
description: "<One sentence that tells a reader what the document contains.>"
---
```

- Make `title` the same text as the first `#` heading.
- Write `description` as a summary of the content. Do not repeat the title.

## Index

- Link each document from `docs/index.md`.
- Update `docs/index.md` in the same pull request when you add, move, or remove a document, or change its title.
- Use the document title as the link text. For a document without a title, name its subject in a few words.

## Paths

- `docs/` is copied to the public [sonar-dotnet](https://github.com/SonarSource/sonar-dotnet) repository. Do not link to files in `private/` or write internal information.
- In a link, use a path relative to the current file.
- In code text, write a repository path from the repository root, for example `analyzers/SonarAnalyzer.sln`.
- For a file in another repository, use a GitHub URL.
- Make sure that each path points to a file or directory that exists.
