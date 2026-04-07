## 1. Public Repository Contract

- [x] 1.1 Add an English `README.md` that explains project scope, release-based installation, supported commands, transcript sources, and JSON output examples.
- [x] 1.2 Add an MIT `LICENSE` file at the repository root.
- [x] 1.3 Update built-in workflow-help content and any related tests so all public command examples use `coldstart-analyzer`.

## 2. Release Identity And Metadata

- [x] 2.1 Update `src/ColdStartAnalyzer/ColdStartAnalyzer.csproj` with stable public metadata including version, description, authorship, repository URL, and executable naming.
- [x] 2.2 Verify that the published Windows artifact name and executable name align with the `coldstart-analyzer` public contract.

## 3. GitHub Automation

- [x] 3.1 Add a GitHub Actions CI workflow that restores dependencies and runs `dotnet test`.
- [x] 3.2 Add a tag-driven GitHub Actions release workflow that publishes a `win-x64` AOT build, packages it as a ZIP, and uploads it to GitHub Releases.
- [x] 3.3 Ensure the release workflow produces an archive whose name clearly includes `coldstart-analyzer` and `win-x64`.

## 4. Verification

- [x] 4.1 Run the test suite after the documentation and command-name updates.
- [x] 4.2 Dry-run the Windows publish flow locally or in workflow-equivalent form to verify that the expected release artifact is produced.
