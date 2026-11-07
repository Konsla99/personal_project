# Local Preview Source Import Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the first resume import read the four configured Markdown files automatically in both local development and local production preview.

**Architecture:** Reuse one loopback-only Vite middleware for development and preview servers. Enable automatic import only at `localhost:4173` or `127.0.0.1:4173`; external static hosting keeps the existing manual file picker.

**Tech Stack:** React, TypeScript, Vite, Vitest, Node.js filesystem APIs.

**Spec:** `docs/features/resume-management-sync.md`

## Global Constraints

- Do not modify the four source Markdown files.
- Do not include resume text in app bundles, extension packages, or test output.
- Use only synthetic values in persistence fixtures; never copy the user's resume into tests.
- Only serve local source files to `localhost:4173` and `127.0.0.1:4173`.
- Preserve manual file selection when the local endpoint is unavailable.
- Do not overwrite an existing IndexedDB workspace with a first-run import.

## Review Focus

- A non-local host or origin must be rejected before source files are read; cover with an endpoint test.
- Unsupported methods and paths must not serve source data; cover with endpoint tests.
- Local preview must register the source endpoint and return no-store metadata; cover with endpoint tests.
- Public static hosting must not attempt local source import; cover the origin predicate with unit tests.
- Existing saved workspaces must remain authoritative; preserve the current early return and inspect it during review.
- Saving must close and reopen IndexedDB without losing the selected alternatives or site mappings; cover with a repository round-trip test.

---

### Task 1: Share the source endpoint across local Vite servers

**Files:**
- Modify: `vite.config.ts`
- Test: `tests/unit/local-source-endpoint.test.ts`

**Interfaces:**
- `createLocalResumeSourcesPlugin(sources)` returns a Vite plugin with development and preview middleware hooks.
- Each source has `sourceLabel` and `filePath` values; tests pass temporary fixture paths and production uses the four configured local paths.

- [x] Add tests that invoke preview middleware, assert a localhost request returns fixture metadata and `no-store`, and assert foreign host, foreign origin, non-GET method, and wrong path do not return file contents.
- [x] Run `npm run test -- tests/unit/local-source-endpoint.test.ts` and confirm the preview hook is missing or the expected guard assertion fails.
- [x] Implement one shared middleware registration helper and attach it to both Vite development and preview hooks, preserving the existing path and origin guards.
- [x] Re-run the focused test and then `npm run test`.

### Task 2: Enable first-run auto-import on local preview

**Files:**
- Create: `src/features/import/local-source-import.ts`
- Modify: `src/features/resume/ResumeWorkspacePage.tsx`
- Test: `tests/unit/local-source-import.test.ts`

**Interfaces:**
- `shouldAutoImportLocalSources(hostname: string, port: string): boolean` returns true only for `localhost:4173` and `127.0.0.1:4173`.

- [x] Add tests for `localhost:4173`, `127.0.0.1:4173`, another localhost port, and a public hostname; confirm the helper is absent.
- [x] Run the focused test and confirm it fails because the helper is absent.
- [x] Implement the helper and replace the development-only gate in the page with this local origin check.
- [x] Re-run the focused test and then `npm run test`.

### Task 3: Align local-run documentation and verify the production preview

**Files:**
- Modify: `README.md`
- Modify: `docs/features/resume-management-sync.md`
- Modify: `docs/releases/2026-11-06-local-mvp.md`

- [x] Document that local `npm run preview` auto-imports the four source files, while public/static hosting uses manual file selection.
- [x] Build with `npm run build`, launch the local preview on port 4173, and make a metadata-only request audit that confirms four source labels and filenames without printing resume text. A one-off importer audit confirms the first preset contains the expected career, education, and project sections.
- [x] Confirm the built JS and extension ZIP contain no configured source-folder paths or source content.
- [x] Record that UI capture and authenticated site forms remain pending if Computer Use is unavailable.

### Task 4: Verify IndexedDB save and reload behavior

**Files:**
- Modify: `package.json`
- Modify: `package-lock.json`
- Test: `tests/unit/profile-repository.test.ts`

**Interfaces:**
- Use the existing `saveWorkspace`, `loadWorkspace`, and `clearWorkspace` repository functions without changing their public signatures.
- Use `fake-indexeddb/auto` only in the test; it is an in-memory implementation of IndexedDB.

- [x] Write a synthetic workspace fixture with two selectable alternatives and per-site preset mappings, save it, then load it through a newly opened database connection and assert the full structure is preserved.
- [x] Run the focused test and confirm it fails because the test IndexedDB implementation is unavailable.
- [x] Add `fake-indexeddb` as a development-only dependency and run the focused test.
- [x] Run `npm run test` and `npm run build`.
