## ADDED Requirements

### Requirement: Tagged releases provide a downloadable Windows binary
The project SHALL provide a tagged release flow that produces a downloadable `win-x64` binary package for end users who do not build the repository from source.

#### Scenario: Publish a Windows release artifact from a version tag
- **WHEN** maintainers create a Git tag for a versioned release
- **THEN** the release flow SHALL build the CLI in Release mode for `win-x64`
- **AND** SHALL publish a self-contained AOT executable
- **AND** SHALL attach a downloadable archive containing the executable to the corresponding GitHub Release

### Requirement: Release artifact naming matches the public CLI contract
The project SHALL name its public Windows release artifacts so users can identify the repository, target platform, and executable command without inspecting the build pipeline.

#### Scenario: Download a release archive
- **WHEN** a user downloads the Windows release package from GitHub Releases
- **THEN** the archive name SHALL include `coldstart-analyzer` and `win-x64`
- **AND** the archive contents SHALL include the `coldstart-analyzer` executable as the primary entry point
