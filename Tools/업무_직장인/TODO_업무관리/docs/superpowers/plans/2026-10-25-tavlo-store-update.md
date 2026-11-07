# Tavlo Store Update Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Prepare the existing Tavlo Store product update for version 1.0.3.0 with Korean and English package/listing support, detailed release notes, and public-safe screenshots.

**Architecture:** Keep the WPF localization resources as the source for in-app Korean and English. Declare both supported languages in the MSIX manifest, rebuild the existing x64 upload package, and update the existing Partner Center submission draft with matching localized metadata.

**Tech Stack:** .NET 10 WPF, Windows Application Packaging Project, MSIX, Partner Center, Markdown.

**Spec:** `docs/store-listing-draft.md`, `docs/PRD_Tavlo_업데이트.md`, and the user's instructions in the current conversation.

## Global Constraints

- Preserve the product identity `Konsla99.Tavlo` and version `1.0.3.0`.
- Declare `ko-KR` and `en-US`, matching the app's Korean and English UI resources.
- Back up `workspace.json` and `user-settings.json` before temporary screenshot data; restore and compare them after capture.
- Update the existing Partner Center Submission 1 draft and save it without submitting for certification or publishing.
- Stage only the manifest, release-note materials, store-listing documentation, TODO status, and requested screenshots/package metadata.

## Review Focus

- The rebuilt package reports both intended language tags and retains x64 identity/version.
- Release notes describe only changes present in the 1.0.1.0-to-1.0.3.0 source history.
- Store screenshots contain only synthetic sample content and meet desktop image dimensions.
- Original workspace and interface settings match their pre-capture backups after restoration.
- Partner Center retains the existing submission and shows saved localized updates without a certification submission.

---

### Task 1: Declare and build the English package language

**Files:**
- Modify: `src/DeskFlow.Package/Package.appxmanifest`
- Output: ignored local artifact `artifacts/microsoft-store/Tavlo_1.0.3.0_x64.msixupload`

- [ ] Add `en-US` beside `ko-KR` in package resources.
- [ ] Build the x64 Store upload package at version `1.0.3.0`.
- [ ] Inspect the package identity, version, architecture, and supported language list.

### Task 2: Write bilingual release notes

**Files:**
- Modify: `docs/store-listing-draft.md`
- Create: `개발일지/개발일지/AdvacedTODO/Tavlo 1.0.3.0 배포 노트.md`

- [ ] Summarize the verified language selector, live Markdown/checklist editor, file/folder path linking, board quick-add, and localization/filter fixes in Korean and English.
- [ ] Keep each Partner Center “What's new” entry within its 1,500-character limit.

### Task 3: Capture and restore listing screenshots

**Files:**
- Create: four desktop PNGs in each listing language under `artifacts/store-listing/ko-KR/` and `artifacts/store-listing/en-US/`.

- [ ] Back up both local JSON data files and record hashes.
- [ ] Temporarily load only synthetic sample tasks; capture four Korean and four English screens at 1366×768 or larger.
- [ ] Restore both original JSON files and verify exact file hashes.

### Task 4: Update the existing Partner Center submission draft

**Surface:** Product `9N1J43WC24KH`, existing Submission 1.

- [ ] Add `en-US` package/listing support while retaining Korean.
- [ ] Enter localized listing copy and release notes; reuse the four screenshots in the matching language entries.
- [ ] Preserve existing support/privacy values; if a required value is missing, leave that field pending instead of inventing contact details.
- [ ] Upload the rebuilt `1.0.3.0` package and save the draft; verify the saved state.
