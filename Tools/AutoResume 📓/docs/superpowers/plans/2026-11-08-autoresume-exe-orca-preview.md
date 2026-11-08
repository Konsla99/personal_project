# AutoResume Executable Launch and Orca Preview Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Windows executable that starts the local AutoResume app and opens it in Orca when available, plus a one-command Orca UI preview workflow.

**Architecture:** A self-contained .NET 8 tray launcher hosts the built Vite assets and matching local-only data endpoints on `localhost:4173`, then opens the system browser for Chrome/Edge extension use. A Node development helper starts Vite and opens the AutoResume Orca worktree browser for UI review.

**Tech Stack:** React/Vite, Node.js, .NET 8 WinForms + ASP.NET Core, Orca CLI.

**Spec:** `docs/superpowers/specs/2026-11-08-autoresume-exe-orca-preview-design.md`

## Global Constraints

- Local source paths and per-site edit URLs remain outside Git and packaged files.
- App and extension communicate only through the existing `http://localhost:4173` origin.
- Wanted remains locked; the launcher does not change site policies or submit site forms.
- The executable starts the app only when the user runs it; Windows sign-in autostart is out of scope.

## Review Focus

- Missing local source config: app still starts and falls back to manual Markdown selection; source endpoint must not expose arbitrary files.
- Missing or invalid site URL config: endpoint returns an empty or validated map without stopping the app.
- Port 4173 occupied by AutoResume: open the existing instance; occupied by another service: show a clear error without terminating it.
- Orca CLI absent or failing: report a clear error and stop the Vite process started by the preview command. The Windows launcher independently opens the system browser.
- Repeated launch and tray exit: reuse the existing app rather than start duplicate servers, and stop only a server owned by this launcher.

---

### Task 1: Share local-only source configuration

**Files:**
- Modify: `vite.config.ts`
- Modify: `src/features/import/local-source-server.ts`
- Create: `src/features/import/local-source-config.ts`
- Modify: `.gitignore`
- Test: `tests/unit/local-source-config.test.ts`

**Interfaces:**
- Produces: `loadLocalSourceConfig(configPath: string): LocalSourceConfig`, validating source labels and paths while treating a missing file as an empty source list.
- Produces: Vite source/site URL endpoints with the same `no-store`, localhost and origin checks for both development and preview servers.

- [x] **Step 1: Write the config tests** for valid entries, missing config, malformed JSON, and invalid path records.
- [x] **Step 2: Run `npm test -- --run tests/unit/local-source-config.test.ts`** and resolve the missing loader before implementation.
- [x] **Step 3: Implement the JSON loader and make Vite use `autoresume.local.json`** without embedding local path literals in tracked config.
- [x] **Step 4: Run the focused tests and existing local-source endpoint tests**; confirm missing config remains non-fatal and source text is returned only by the local endpoint.

### Task 2: Build the Windows launcher

**Files:**
- Create: `launcher/AutoResume.Launcher/AutoResume.Launcher.csproj`
- Create: `launcher/AutoResume.Launcher/Program.cs`
- Create: `launcher/AutoResume.Launcher/LocalAppHost.cs`
- Create: `scripts/package-launcher.mjs`
- Modify: `package.json`

**Interfaces:**
- Produces: `dotnet publish` self-contained `dist/launcher/AutoResume.exe` plus the built static files under `dist/launcher/wwwroot`.
- Produces: a loopback server matching existing source and site URL endpoint JSON schemas and refusing foreign Host/Origin requests.
- Produces: system-browser open operation and tray Exit action; Orca Browser is used by the separate development command.

- [x] **Step 1: Add a Windows launcher smoke test** that runs the published executable, checks the root and endpoint status/headers, and exits the launcher cleanly.
- [x] **Step 2: Run the smoke test before implementation** and confirm it fails because no launcher exists.
- [x] **Step 3: Implement the ASP.NET Core host and tray lifecycle**; bind only `localhost:4173`, serve `wwwroot`, validate both local endpoints, and close only the child server owned by this launcher.
- [x] **Step 4: Package the Vite `dist` files into `wwwroot` and publish a self-contained single-file Windows executable.** Do not copy either ignored local config.
- [x] **Step 5: Run the smoke test and verify the launcher serves the AutoResume page.**

### Task 3: Orca UI development preview

**Files:**
- Create: `scripts/dev-orca.mjs`
- Modify: `package.json`
- Create: `AGENTS.md`
- Modify: `README.md`
- Test: `tests/unit/orca-preview.test.ts`

**Interfaces:**
- Produces: `npm run dev:orca`, which starts or reuses Vite, selects the matching AutoResume Orca setup, and focuses its Browser tab.
- Produces: AutoResume project instructions requiring the browser preview after UI changes and distinguishing preview from supported Chrome/Edge sync.

- [x] **Step 1: Write failing tests** for Orca CLI arguments and readiness behavior.
- [x] **Step 2: Run the focused test and correct the worktree selector against Orca's available project setups.**
- [x] **Step 3: Implement the development helper** with Vite child cleanup, current-project selection, tab reuse and focus; report a useful error if Orca is unavailable.
- [x] **Step 4: Run focused tests, then execute `npm run dev:orca` from the AutoResume project folder** and inspect the page in Orca Browser.

### Task 4: Documentation and release verification

**Files:**
- Modify: `README.md`
- Modify: `docs/features/resume-management-sync.md`
- Create: `docs/releases/2026-11-08-exe-orca-preview.md`

- [x] **Step 1: Document one-time build, executable startup, tray exit, Orca preview, Chrome/Edge sync, and the local config boundary.**
- [x] **Step 2: Run the full test suite, `npm run build`, launcher smoke test, `git diff --check`, and extension syntax checks.**
- [x] **Step 3: Record exact results, local preview evidence, and limits; stage only AutoResume files and commit.**
