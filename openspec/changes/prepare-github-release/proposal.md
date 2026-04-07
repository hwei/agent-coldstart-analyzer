## Why

The repository already contains the core CLI logic and passing tests, but it is not yet packaged as a public-facing GitHub project that other users can discover, download, and run. Before publishing, the project needs a clear repository contract: public documentation, a license, continuous verification, and a repeatable Windows release flow that produces a downloadable binary.

## What Changes

- Add public repository documentation in English, centered on binary download and CLI usage.
- Add an MIT license so the repository can be published with explicit reuse terms.
- Add GitHub Actions CI that runs the automated test suite on repository changes.
- Add a GitHub Actions release workflow that builds and publishes a `win-x64` AOT binary for tagged releases.
- Align public command references so documentation and built-in workflow help consistently use `coldstart-analyzer`.
- Add project metadata needed for stable public releases, including author and repository information.

## Capabilities

### New Capabilities
- `windows-release-distribution`: Define how tagged releases produce a downloadable Windows binary artifact for end users.

### Modified Capabilities
- `workflow-help`: Update public workflow-help guidance so command examples consistently use `coldstart-analyzer`.

## Impact

- Affects repository-level assets such as `README.md`, `LICENSE`, and `.github/workflows/*`.
- Affects CLI project metadata in `src/ColdStartAnalyzer/ColdStartAnalyzer.csproj`.
- Affects built-in workflow-help content and its canonical spec.
- Establishes the first public GitHub release path for the project under the `hwei` account.
