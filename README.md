# RestoPanel

**An offline restaurant operations desktop app built with C#, .NET 10, Windows Forms and SQLite.**

RestoPanel connects the daily workflow of a small restaurant: choose a table, add an order, follow kitchen preparation, record cash or card payments, and review the day's activity. Changes persist locally across restarts.

![RestoPanel dashboard with real persisted demo activity](docs/images/overview.png)

[Türkçe kullanım kılavuzu](docs/USER_GUIDE.tr.md) · [Architecture](docs/ARCHITECTURE.md) · [CV project description](docs/CV.tr.md)

## What works

- **Table and order workflow:** configurable table numbers, seating capacities and service areas; one open bill per table; quantity, note and stock validation; preparation states; pending-order cancellation and table transfers.
- **Payments:** cash, card and mixed tender; partial payments; cash change calculation; automatic bill closure; duplicate-request protection. Historical order prices are retained when menu prices change.
- **Products and inventory:** product creation and editing, availability, opening stock, restocking, waste records and low-stock indicators. Inventory tracks saleable product units.
- **Reservations:** capacity checks, overlapping-slot prevention, guest check-in and cancellation. Check-in opens a bill so the table stays occupied.
- **Accounts and access:** first-run manager setup, four roles, salted PBKDF2 password hashes, temporary-password replacement, login lockout and active-session checks when an account is disabled.
- **Operational records:** daily collections, closed-bill product sales reports, date filtering, CSV export, text bill documents, audit history and online database backups.

## Try it

### From source

Requirements: Windows, [.NET 10 SDK or later](https://dotnet.microsoft.com/download/dotnet/10.0), and Internet access for the initial NuGet restore. The app itself works offline.

```powershell
dotnet restore RestoPanel.slnx
dotnet run --project RestoPanel.csproj -- --demo
```

Demo accounts: `manager`, `waiter`, `cashier`, `developer`. Shared **demo-only** password: `RestoDemo2026!`.

Demo mode seeds a separate database. It never uses the normal workspace's database. For normal use, omit `--demo`; the first launch asks you to create your own manager account and starts with no sales or products.

```powershell
dotnet run --project RestoPanel.csproj
```

### Windows portable package

```powershell
./scripts/publish.ps1
```

Download `RestoPanel.zip` from the [latest GitHub release](https://github.com/ManRooster/RestoPanel/releases/latest) or use the ZIP from the local `artifacts` directory. Extract the ZIP and run `RestoPanel.exe`. The package includes the .NET runtime. Open `Demo.bat` and choose **1** to load the sample data and open the demo. To start with fresh sample data, close the demo window, choose **2**, and confirm by typing `SIL`. The menu clears the demo database and its SQLite sidecar files. `QUICK_START.txt` explains setup and data locations.

## A two-minute walkthrough

1. Launch demo mode and sign in as `manager`.
2. Select **Garson → Masalar → Masa 04**. Review its persisted bill, then use **Menü & sipariş** to add an item.
3. Open **Mutfak takibi** and double-click an order to move it through its preparation states.
4. Select **Kasiyer → Açık adisyonlar**, choose the table and select **Ödeme al**. Register cash, card or mixed payment. A remaining balance keeps the bill open.
5. Open **Müdür → Genel bakış / Raporlar** to inspect the updated totals. Right-click the report to export CSV.

![Table management and selected bill](docs/images/tables.png)

![Order menu with live stock availability](docs/images/orders.png)

## Architecture

```mermaid
flowchart LR
    UI[Windows Forms UI] --> App[RestaurantService]
    App --> Domain[Models and business rules]
    App --> Contract[IRestaurantStore]
    SQLite[SqliteRestaurantStore] -. implements .-> Contract
    SQLite --> DB[(Local SQLite database)]
    Tests[xUnit tests] --> App
    Tests --> SQLite
```

| Project / folder | Responsibility |
|---|---|
| `RestoPanel.csproj`, `UI/` | Desktop composition, views, input dialogs and navigation |
| `Core/`, `Models/`, `Enums/`, `Interfaces/` | Use cases, authorization, domain models and storage/payment contracts |
| `Infrastructure/` | Normalized SQLite schema, parameterized SQL, transactions, backups and isolated demo seeding |
| `tests/RestoPanel.Tests/` | Domain and real SQLite integration tests |
| `tools/RestoPanel.Smoke/` | Windows-only UI rendering checks and reproducible demo screenshots |

The original course project's `IPayment`, abstract `Payment`, `CashPayment` and `CardPayment` remain part of the working application. Cash payments override the virtual receipt method; mixed payments are displayed through the common interface.

## Data integrity decisions

- Money uses `decimal` in business logic and integer kuruş in SQLite, avoiding binary floating-point amounts.
- An order's product name and unit price are copied at creation, preserving historical totals.
- Order, stock, payment and audit changes commit together in a transaction. A failing statement rolls the whole operation back.
- A revision check rejects stale writes; a partial unique index prevents two open bills for the same table.
- Payment request IDs make repeated submissions idempotent. No card numbers or bank credentials are stored.
- The repository updates changed records; archived sales and audit records remain available for reporting.

## Verify

```powershell
./scripts/verify.ps1
```

This restores and builds the solution with warnings treated as errors, runs the xUnit suite, and renders all 16 workspaces plus the entry dialogs using isolated demo databases. UI images are written under the ignored `artifacts/` directory.

The suite covers payment totals, partial/duplicate payments, invalid input, stock rollback, historical prices, authorization, login lockout, reservation conflicts, table configuration, backups, transaction rollback and stale writes. GitHub Actions runs verification and creates a downloadable Windows artifact on pushes and pull requests. The workflow's remote run status is available after the code is pushed to GitHub.

## Storage and backup

Normal workspace: `%LOCALAPPDATA%\RestoPanel\data\restopanel.db`.

Demo workspace: `%LOCALAPPDATA%\RestoPanel\demo\restopanel-demo.db`.

Managers can create a consistent backup from **Sistem → Veri araçları**. See the [restore instructions](docs/USER_GUIDE.tr.md#yedekleme-ve-geri-yükleme). Local databases, logs, IDE files and build artifacts are excluded from Git.

## Scope

This release targets a single Windows workstation. Card transactions are **manual collection records** made after external POS approval; there is no bank gateway integration. Exported bill documents are informational, not fiscal receipts. Ingredient recipes, remote multi-terminal synchronization and accounting integrations are outside this release.

## License

[MIT](LICENSE)
