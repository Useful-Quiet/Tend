# Tend — current project context

## 0.1.0 — publication requested (2026-12-17 Central)
Owner explicitly approved the MVP, acceptance criteria, C# WinForms/.NET Framework architecture, MIT license and appropriate reuse through candidate preparation. Owner explicitly authorized publication of the tested 0.1.0 candidate with documented visual exceptions on 2026-12-17 Central. See [private MVP and acceptance criteria](https://github.com/Useful-Quiet/Standards/blob/main/products/Focus-MVP.md). Scope: standalone one focus/break timer, local preferences, quiet opt-in notifications, tray/startup and secure per-user installer/updater. No account, telemetry, history, automatic cycling or integrations. Application and release scripts are implemented; original contributions MIT, applicable Tempo/Cubby attribution packaged.

## Verified candidate
- Repository Useful-Quiet/Tend, ID 1500259609, main. Candidate [run 49994909387](https://github.com/Useful-Quiet/Tend/actions/runs/49994909387), workflow ID 457551866, accepted-source candidate SHA `a4210e076014e17f108383d67a9a8cee54593a6e` (owner accepted with documented exception).
- Build job 154107115118 succeeded: Windows compile; 14 release infrastructure, 33 updater and 27 timer/preferences/display regression checks passed; assembly/package checks and candidate upload passed. CS0649 reflection-populated JSON DTO fields emitted nonblocking warnings; updater tests passed. Installed validation reported below.
- Guarded reservation job 154107322083 succeeded. Independently verified lightweight `v0.1.0` points at exact candidate SHA; no public stable release exists.
- Sole promotion source: artifact 17088822103, `Tend-0.1.0-release-package`, 38,525 bytes, SHA-256 `c0118d7093d9d43753a1b1a465641d89c408d4046eaad7459ddf9b4b68874f58`, expiry 2027-03-17 UTC. Inner `Tend-0.1.0.zip`, 38,619 bytes, SHA-256 `23b8b041d51bbab3a17e6fb93034d5da4bd7433b52fd0387964693fd545cbf29`. Downloaded exact artifact independently; matched outer/inner digests, expected archive entries, integrity and SOURCE-COMMIT.txt. Raw Windows artifact 17088182766 is not promotion source. Executable unsigned.
- Owner reports installed version 0.1.0; published version remains null. First release has no real newer-version upgrade path to validate; validate on subsequent release. Publication workflow has not yet run.

## Installed validation — 2026-12-17 Central
Owner reports checks 1–8 and 10 passed; check 9 did not pass because Tend's visual appearance does not match Tempo. Owner also reported irregularities with the top buttons and indicated both concerns can be deferred. Do not infer keyboard/scaling subchecks independently or treat the exception as a passing check. Track visual alignment and top controls in [issue #1](https://github.com/Useful-Quiet/Tend/issues/1); deferred work, not approved scope.

## Next action
Owner explicitly approved publication with the documented exception. Publication-only temporary-directory typo corrected; isolated mock promotion smoke checks passed (valid exact bytes, reject mismatched digest, reject missing acceptance). Explicit promotion request submitted. Accepted application bytes and tag remain unchanged. Never rebuild accepted bytes. Follow [release plan](docs/release-plan.md) and shared promotion requirements.
