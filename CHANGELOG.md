# Changelog

## 1.1.0 — RestoPanel branding and Windows release

- Added the new RestoPanel emblem to the Windows executable, sign-in screen and main navigation.
- Published the Windows x64 application as `RestoPanel.exe` in a self-contained `RestoPanel.zip` package.
- Added the demo menu to load or clear sample data from a separate workspace.
- Standardized the project, solution and repository names as RestoPanel.

## 1.0.0 — Persistent desktop release

- Replaced display-only sample actions with saved table, order, kitchen, reservation, inventory and payment workflows.
- Added separate application and SQLite persistence projects, schema constraints, atomic writes and revision checks.
- Added first-run setup, account lifecycle, role checks, password hashing and login lockout.
- Added partial and mixed tender, duplicate-request protection, bill documents, live reports, CSV export and backups.
- Preserved and integrated the interface/abstract-class payment hierarchy.
- Added high-DPI rendering fixes, isolated demo mode, xUnit tests, UI smoke checks, documentation and Windows packaging CI.
