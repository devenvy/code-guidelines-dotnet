# Development

Requires the .NET SDK in `global.json`.

```sh
dotnet build -c Release                                   # warnings are errors outside Debug
dotnet test --solution DevEnvy.CodeGuidelines.slnx -c Release
dotnet format DevEnvy.CodeGuidelines.slnx --verify-no-changes
dotnet run --project tools/RuleUpdater -c Release -- verify
```

The repository applies its own guidelines: `Directory.Build.props` and `Directory.Build.targets`
import `src/CodeGuidelines/buildTransitive/` directly (a package cannot reference itself) and point it
at the master `.editorconfig`.

## Layout

| Path | |
|---|---|
| `.editorconfig` | The master: options plus one severity line for every rule. Packed as `buildTransitive/DevEnvy.CodeGuidelines.editorconfig` |
| `src/CodeGuidelines/` | The package: `buildTransitive/` props and targets, `stylecop.template.json`, `BannedSymbols.txt`, `test-relaxations.editorconfig`, `enforced-rules.txt` (generated), `Tests.runsettings` |
| `tools/RuleDiscovery/` | Lists the analyzers whose rules are decided, and nothing else. Kept apart from the rule updater so the updater's own dependencies (Roslyn brings `Microsoft.CodeAnalysis.Analyzers`) never add rules to the package |
| `tools/RuleUpdater/` | Keeps the master complete and writes the bot reports |
| `test/Corpus/` | House-style code that must build with zero findings, on every supported SDK |
| `test/CodeGuidelines.Tests/` | Rule updater units, package tests (packs the package and builds fresh consumers), scrub test |
| `eng/` | CI scripts: SDK matrix, corpus SDK, next version |

## Rule updater

```sh
dotnet run --project tools/RuleUpdater -c Release -- <command>
```

| Command | |
|---|---|
| `add` | Adds every rule the analyzers ship that has no line (as `warning`, `not vetted`), removes lines for rules they no longer ship, refreshes the generated comments, rewrites `enforced-rules.txt`. Severities, reasons and vetted state are kept |
| `verify` | Fails when a rule is missing or stale, or `enforced-rules.txt` is out of date |
| `vet` | Removes every `not vetted` marker |
| `report dependabot\|review\|release` | Markdown tables for the bot comment, the review PR and release notes |

To change a rule, edit its line: the severity, and for anything turned off a `reason:` right after
`#` (or after `not vetted;`). `add` keeps both. Then run `add` (or `verify`) to update
`enforced-rules.txt`.

## Autopilot

- **Dependabot** opens one weekly PR per ecosystem (NuGet, GitHub Actions, the SDK in `global.json`)
  with a 7-day cooldown. In CI, `dependabot-rules` runs `add` and `dependabot-rules-commit` commits
  the result as devenvy-bot, which re-runs CI. `build-test` builds the corpus on every supported SDK
  and this repository, and on the newest SDK writes a report (package versions, new rules, rules that
  fire, removed rules) that `dependabot-report` posts as a comment. devenvy-bot enables auto-merge, so
  the PR merges when `result` passes. A new rule that fires on the corpus or this repository keeps the
  PR red until someone fixes the code or turns the rule off.
- **Conflicting Dependabot PRs** (`dependabot-recreate.yml`): once devenvy-bot has committed to a
  Dependabot PR, Dependabot stops rebasing it, so a second PR that also added rules conflicts after the
  first merges. After every push to `main` (and daily) the bot comments `@dependabot recreate` on
  conflicting Dependabot PRs. If Dependabot does not act on the bot's comment, post it yourself.
- **Review PR** (`review-rules.yml`, weekly): one PR on `bot/decide-rules` that removes the
  `not vetted` markers, with tables of what is being vetted on, off, and what you changed on the
  branch. Turn rules off on that branch before merging. It is never merged automatically and nothing
  waits on it; it closes itself when nothing is left to review.
- **Releases** (`release.yml`): every push to `main` that changes what ships is released —
  `eng/next-version.sh` picks minor (rules changed) or patch, CI runs, the package is packed (in a job
  without a publishing token), then attested and published to nuget.org from the `nuget` environment,
  and a GitHub release is created with the rule tables. For a major, run the workflow on `main` with
  the version. A tag always points at the commit that was published: if a run publishes but fails to
  tag, the next one stops with an error; tag the published commit by hand and re-run.

## One-time setup

- **devenvy-bot** GitHub App installed on the repository, with Contents, Pull requests and Workflows
  read and write (Workflows lets it merge GitHub Actions updates). Org variable `DEVENVY_BOT_CLIENT_ID`
  and org secret `DEVENVY_BOT_PRIVATE_KEY`, and both as org Dependabot secrets.
- **`nuget` environment** restricted to the `main` branch. With a required reviewer, every release waits
  for approval before it is published.
- **nuget.org trusted publishing**: a policy for this repository, workflow `release.yml` and environment
  `nuget`, owned by the account in the repository variable `NUGET_USER`.
- **Branch protection** on `main`: require the `result` check; allow auto-merge.

