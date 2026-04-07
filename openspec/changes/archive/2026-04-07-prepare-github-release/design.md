## Context

The repository already has a working CLI and passing tests, but it is still shaped like an internal implementation workspace rather than a public GitHub project. The missing work is mostly repository-facing: clarify how users discover and run the tool, define how maintainers verify it automatically, and make tagged releases produce a stable Windows binary that matches the documented command name.

This change also resolves a naming split that currently exists between the implementation and the workflow-help spec. The implementation prints `coldstart-analyzer`, while the workflow-help spec still refers to `coldstart`. Public release work should not proceed while these contracts disagree.

## Goals / Non-Goals

**Goals:**
- Make the repository publishable under `hwei/agent-coldstart-analyzer` with a clear public-facing contract.
- Document the tool in English for users who download a release binary instead of building from source.
- Add CI that validates the repository by running the existing automated tests.
- Add a tagged-release workflow that produces a downloadable `win-x64` AOT artifact.
- Standardize public command references on `coldstart-analyzer`.
- Add release metadata so versioned binaries and repository links are stable.

**Non-Goals:**
- Publishing to NuGet or any package manager.
- Supporting Linux or macOS binaries in this change.
- Expanding the CLI feature set beyond existing commands.
- Introducing human-readable report rendering or installer packaging.
- Reworking the core transcript-analysis model.

## Decisions

### 1. Treat GitHub Releases as the primary distribution channel

The public installation path will be "download the latest release ZIP, extract it, and run `coldstart-analyzer.exe`". This matches the user's desired distribution model and avoids introducing package-manager decisions before the CLI contract has matured.

Alternative considered:
- Document `dotnet run` or source builds as the main path. Rejected because the stated goal is a direct binary download experience.

### 2. Release only `win-x64` in the first public workflow

The release workflow will publish a single Windows AOT target. The repository already contains a Windows-oriented AOT publish profile, and limiting the first release to one runtime keeps the workflow, release naming, and support expectations narrow.

Alternative considered:
- Release a multi-platform matrix immediately. Rejected because it adds workflow complexity and support surface before there is evidence of demand.

### 3. Separate repository-delivery work from product-behavior specs

README, LICENSE, CI, and project metadata are important deliverables, but most of them are repository packaging rather than product runtime behavior. This change therefore adds only one new behavior spec for Windows release distribution, while implementation and documentation details live in design and tasks.

Alternative considered:
- Create specs for README or CI behavior. Rejected because those are repository maintenance concerns, not end-user runtime contracts.

### 4. Standardize all public command references on `coldstart-analyzer`

The repository name remains `agent-coldstart-analyzer`, while the executable and all documented commands use `coldstart-analyzer`. Workflow-help specs and content will be updated to match this command name so the implementation, specs, and README share one public contract.

Alternative considered:
- Rename the CLI to `coldstart`. Rejected because the user explicitly chose `coldstart-analyzer`.

### 5. Use tag-driven GitHub release automation

The release workflow will trigger from version tags such as `v0.1.0`, build the Release configuration, publish the `win-x64` AOT output, package it into a ZIP, and attach that ZIP to the GitHub Release. This gives maintainers an intentional release boundary and keeps ordinary branch pushes separate from release publication.

Alternative considered:
- Publish on every merge to `main`. Rejected because release publication should be deliberate and versioned.

### 6. Keep CI minimal and fast

CI will focus on restoring dependencies and running `dotnet test`. It will not build release artifacts, perform packaging, or duplicate the release workflow. That separation keeps ordinary validation fast and avoids blurring the difference between "this commit is healthy" and "this tag is ready to ship."

Alternative considered:
- Build AOT artifacts in CI on every push. Rejected because it increases runtime and duplicates release-only concerns.

### 7. Add release metadata directly in the CLI project file

The CLI project file will carry stable metadata such as version, authorship, description, assembly/package identity, and repository URL. This keeps release identity close to the shipped executable instead of scattering it across workflow scripts only.

Alternative considered:
- Encode all naming and metadata only in workflow YAML. Rejected because project identity should live with the build target.

## Risks / Trade-offs

- [Risk] Windows-only release coverage may disappoint users on other platforms. → Mitigation: state the supported target clearly in README and release assets.
- [Risk] AOT publishing on GitHub Actions may expose environment-specific build issues. → Mitigation: keep the release target single-runtime and reuse the existing project publish settings.
- [Risk] Public documentation can drift from the CLI output over time. → Mitigation: document only current supported commands and keep command naming aligned in specs and built-in help.
- [Risk] Tag-driven publishing can fail late if release packaging is never exercised beforehand. → Mitigation: keep the workflow simple and rely on CI plus local release dry-runs during implementation.
