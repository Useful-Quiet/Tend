# Tend — current project context

## Current checkpoint — 2026-12-17 Central
Public repository Useful-Quiet/Tend (stable ID 1500259609), default branch main. Owner approved entry into the Useful Quiet Development Framework and creation of a public repository. **No source executable, candidate, installed version, published release, tag, or approved release scope exists.** 0.1.0 is proposed. Review the private [MVP and acceptance criteria](https://github.com/Useful-Quiet/Standards/blob/main/products/Focus-MVP.md); do not implement until the owner explicitly approves release scope and acceptance.

## Product and proposed architecture
Standalone Windows 11 movable desktop focus/break timer, configurable intervals, optional task label and quiet opt-in notification, local preferences and tray controls. No account, telemetry, cloud, task lists, app blocking or analytics. Exact behavior and exclusions are in the private MVP. Recommended implementation baseline is Windows WinForms/.NET Framework, following verified Tempo and Cubby patterns for display scaling, shell/tray, updater and per-user installer when compatible. The release chat must select and verify the architecture, code reuse/licenses, exact approved palette values, data paths, installer/recovery and timer timing semantics before implementation. Do not copy another app's repository ID or persisted data paths.

## Release infrastructure
[Release plan](docs/release-plan.md) specifies candidate-only build, explicitly separate publication and exact-artifact gates; executable CI is not yet implemented or tested. Validate implementation adaptations in the approved cycle. No source, workflow triggers, test results or publication are claimed. Versioned candidate artifact proposed: Tend-0.1.0-release-package.

## Next action
Open dedicated Tend — 0.1.0 chat. Read shared/local instructions and the private MVP, verify current repo identity and no existing release/candidate, present exact proposed scope and acceptance criteria for owner approval. Discuss architecture and licensing before reuse or publication. Update roadmap/status if scope is explicitly approved. See [ROADMAP.md](ROADMAP.md) and [STATUS.json](STATUS.json).
