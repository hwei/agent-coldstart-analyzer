## MODIFIED Requirements

### Requirement: CLI provides built-in workflow help for suspicious session triage
The system SHALL provide built-in workflow help that explains how to select representative suspicious sessions from a scan report. Users access workflow help via the `coldstart-analyzer help <workflow-name>` command.

#### Scenario: Read suspicious-session triage help
- **WHEN** the user runs `coldstart-analyzer help suspicious-session-triage`
- **THEN** the system SHALL return guidance that uses scan reports as input
- **AND** SHALL explain that suspicious results are ranked by session, not by interval
- **AND** SHALL explain that Claude Code and Codex rankings must be reviewed separately before mixed final selection

### Requirement: CLI provides built-in workflow help for documentation-gap review
The system SHALL provide built-in workflow help that explains how to review one suspicious session for likely documentation gaps.

#### Scenario: Read documentation-gap review help
- **WHEN** the user runs `coldstart-analyzer help doc-gap-review`
- **THEN** the system SHALL describe the required inputs, including one ranked session, its transcript, and project documentation
- **AND** SHALL explain how to distinguish likely documentation gaps from intrinsic task complexity or other non-documentation factors
