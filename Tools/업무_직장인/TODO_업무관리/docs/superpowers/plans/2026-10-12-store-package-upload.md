# DeskFlow Microsoft Store Package and Upload Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build an x64, self-contained MSIX upload package for the existing Partner Center product and upload it to that product's draft without submitting it for certification.

**Architecture:** Retarget the WPF app to .NET 10 LTS and use a Windows Application Packaging Project with the Partner Center identity. Produce a versioned `.msixupload`, validate its contents and package metadata, then upload it to the specified product's Packages page.

**Tech Stack:** C# WPF, .NET 10 SDK, Windows Application Packaging Project, MSIX, Windows SDK MakeAppx/WACK, Partner Center.

**Spec:** `docs/store-packaging.md` and `docs/superpowers/specs/2026-10-08-deskflow-design.md`.

## Global Constraints

- Preserve the current branch `WinApp/AdvancedTODO` and unrelated worktree changes.
- Use Store identity `Konsla99.Tavlo`, publisher `CN=06409E94-4485-4E9D-9EE1-3749DB747A79`, publisher display name `Konsla99`.
- Package architecture is x64 and initial package version is 1.0.0.0 because Partner Center currently lists no active packages.
- Package dependencies must be included so Store users do not need to install .NET separately.
- Upload only to product ID `9N1J43WC24KH`; do not submit for certification or publish.
- Keep generated packages outside Git staging and do not alter pre-existing artifacts.

## Review Focus

- Store identity values must match Partner Center exactly; verify the manifest and uploaded package metadata.
- The x64 app package must carry its runtime and launch through the packaged desktop entry point.
- The local package and `.msixupload` must be distinct from unrelated artifacts and retain reproducible version/architecture names.
- Upload must land under the specified Tavlo draft, and the workflow must stop before certification submission.
- Persisted workspace data stays in the user's local app data location; this packaging change must not redirect or delete it.

---

### Task 1: Build the Store package

**Files:**
- Modify: `src/DeskFlow/DeskFlow.csproj`
- Modify: `DeskFlow.sln`
- Create: `src/DeskFlow.Package/DeskFlow.Package.wapproj`
- Create: `src/DeskFlow.Package/Package.appxmanifest`
- Create: `src/DeskFlow.Package/Assets/*`
- Modify: `docs/store-packaging.md`, `TODO.md`
- Output (not committed): `artifacts/microsoft-store/Tavlo_1.0.0.0_x64.msixupload`

**Interfaces:**
- Consumes: Store identity and product ID above; existing WPF project at `src/DeskFlow/DeskFlow.csproj`.
- Produces: A release x64 MSIX plus `.msixupload` for Store upload.

- [x] Confirm the current project builds before changes and install/use a .NET 10 SDK without replacing the existing .NET 8 SDK.
- [x] Retarget the WPF project to `net10.0-windows10.0.19041.0` and add the WAP project with the exact Store identity and runtime deployment settings.
- [x] Build Release x64 and create the Store upload artifact in a new, non-conflicting artifact directory.
- [x] Verify build exit code, manifest identity/version/architecture, upload archive contents, and package contents by unpacking with MakeAppx. The installed MakeAppx does not offer a `validate` command; its package operation succeeded.
- [ ] Run Windows App Certification Kit and verify installed-package data behavior; not included in upload-only scope.
- [x] Update Store packaging notes and mark only completed TODO items.
- [ ] Run `git diff --check` on scoped source/doc files and commit only those files as `feat : Microsoft Store MSIX 패키징 구성`.

### Task 2: Upload the package to Partner Center

**Files:**
- External destination: Partner Center product `9N1J43WC24KH`, submission draft.
- Modify: `docs/store-packaging.md` only if the upload result needs recording.

**Interfaces:**
- Consumes: The verified `.msixupload` from Task 1.
- Produces: Package validation status visible in the existing Partner Center draft.

- [ ] Upload the verified `.msixupload` on the specified product's Packages page.
- [ ] Confirm the package is attached and read Partner Center's validation result.
- [ ] Stop before any Submit for certification or publish action.
- [ ] If upload succeeds, record the draft upload state in the Store packaging notes and commit only that note; otherwise report the exact Partner Center blocker.
