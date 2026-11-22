# Label Memo App

## Scope

This directory is the Android project root. Keep the app source, app-specific guidance, design, implementation plan, UI mockup, and distributable APK inside this directory.

## Architecture

- Keep Room entities, DAOs, database setup, and repository operations in `app/src/main/java/com/vtoree/memo/data/`.
- Keep shared screen state and app flow in `ui/`; group user-facing screens under `ui/labels/` and `ui/cards/`.
- Keep Android entry and theme setup small. Add another layer only when it has a separate responsibility.
- Room is the source of truth for user data. UI reads observable repository flows and sends writes through repository transactions.
- Label kinds and information fields are created by the user. Do not seed or hard-code labels or field names. Card title is separate from each label's fields.

## Data and deletion

- Store records in Room under app-private internal storage. Do not write user backups to shared or external storage.
- Keep cloud backup and device-transfer backup disabled in the manifest and both backup-rule formats.
- Schema field deletion removes that field's values across cards in its label; label and card deletion cascade through their child records. Explain the affected data and ask for confirmation in the UI.
- When changing Room entities, keep the database schema version and migration strategy aligned.

## Change and commit workflow

- Make one coherent user-visible or infrastructure change per commit. Do not combine unrelated tasks.
- Stage only files for the task being committed and use a short `feat:`, `fix:`, `docs:`, `chore:`, or `build:` message.
- Before each commit, inspect `git diff --cached`, run `git diff --cached --check`, and build with `.\gradlew.bat :app:assembleDebug` when source or build configuration changed.
- The local project build command is `.\gradlew.bat :app:assembleDebug`; the distributable is `outputs/PeopleNotes.apk`.
- Put project documentation in `docs/`. Keep generated Gradle/Android build output untracked.
