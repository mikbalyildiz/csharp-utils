# Contributing

**English** | [Türkçe](../tr/KATKI.md)

Thanks for taking the time to improve csharp-utils. Bug reports, fixes and new
helpers are all welcome.

## Before you open a pull request

1. Open an issue first for anything larger than a small fix, so we can
   agree on the API.
2. Build and run the tests:

   ```sh
   dotnet test en/code/CSharp.Utils.sln
   dotnet test tr/kodlar/CSharp.Utils.sln
   ```

3. Every change goes into both trees: `en/code` (English comments) and
   `tr/kodlar` (the same code with Turkish comments). Update the module's
   README in both when you add or change a public function.

## Code style

- Nullable reference types are on and warnings are errors; keep the build clean.
- Give every public member an XML doc comment (the build enforces it).
- Use file-scoped namespaces.
- New code comes with xUnit tests in the matching `tests/` project.
- Formatting follows `.editorconfig`.

## Commit messages

[Conventional Commits](https://www.conventionalcommits.org/) with the
module as scope, for example `feat(extensions): add ToSentenceCase` or
`fix(validation): accept lower-case IBANs`.
