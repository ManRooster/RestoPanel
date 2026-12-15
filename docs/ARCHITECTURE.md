# Architecture and engineering decisions

RestoPanel is a single-workstation Windows desktop application. Its application and persistence projects target plain `net10.0`; the UI and rendering harness target `net10.0-windows`.

## Dependency direction

The WinForms project composes `RestaurantService` with `SqliteRestaurantStore`. The service depends on `IRestaurantStore`, not on SQLite or controls. Infrastructure references Core; Core does not reference Infrastructure or the UI. Existing domain files remain in their original folders and are linked into the Core project to keep the course project's structure recognizable.

`Form1` handles navigation and view rendering. Separate partial files contain editors and payment entry. Reusable dialogs collect input; the service performs authorization and business validation regardless of which view called it.

## Write lifecycle

```mermaid
sequenceDiagram
    participant UI as Desktop
    participant S as RestaurantService
    participant R as SQLite store
    UI->>S: AddOrder / RegisterPayment
    S->>R: Load consistent snapshot
    R-->>S: State and revision
    S->>S: Active account, role and business checks
    S->>S: Update bill, inventory and audit records
    S->>R: Save(state, expectedRevision)
    R->>R: Begin transaction; compare revision
    R->>R: Parameterized upserts of changed rows
    R->>R: Commit or rollback
    R-->>UI: Updated data on refresh
```

Snapshot reads use a transaction so related tables cannot be read at inconsistent revisions. Writes acquire the SQLite write transaction before the revision compare-and-swap. A stale revision is rejected rather than merged. No retry silently repeats a financial mutation.

State is loaded per use case, which keeps the service simple and testable at this application's local scale. Writes compare deterministic row fingerprints and upsert only changed records. This is not a distributed event store or a large-volume reporting engine.

## Schema

```mermaid
erDiagram
    USERS ||--o{ BILLS : opens
    RESTAURANT_TABLES ||--o{ BILLS : hosts
    BILLS ||--o{ ORDER_ITEMS : contains
    PRODUCTS ||--o{ ORDER_ITEMS : snapshots
    BILLS ||--o{ PAYMENTS : receives
    USERS ||--o{ PAYMENTS : records
    PRODUCTS ||--o{ STOCK_MOVEMENTS : tracks
    RESTAURANT_TABLES ||--o{ RESERVATIONS : reserves
    USERS ||--o{ AUDIT_LOGS : performs
```

`app_meta` holds the application revision; `PRAGMA user_version` tracks schema version 1. A newer unsupported schema is rejected. Foreign keys, positive amount/stock checks, unique usernames/payment references and a partial unique open-bill index supplement the service's checks.

Balances use exact decimal arithmetic and integer minor units in SQLite. Order items retain price and name snapshots. Product deactivation, order cancellation and reservation completion preserve the original records. Revenue and stock numbers are derived from persisted transactions, never seeded display strings.

## Authentication and authorization

The first production startup creates a manager chosen by the user; there is no shared production credential. Passwords are hashed with per-password 128-bit random salts, PBKDF2-SHA512 at 210,000 iterations and a 256-bit output. Verification uses fixed-time comparison. Five failed login attempts lock an account for five minutes. Staff accounts receive temporary passwords and must replace them before running use cases.

| Role | Application capabilities |
|---|---|
| Waiter | Orders, kitchen status, table transfers, reservations, open bills |
| Cashier | Payment records, collection views, collection exports and bill documents |
| Manager | Operational workflows, tables/products/stock/personnel, reports, backups and diagnostics |
| Developer | Diagnostics and audit views; no stock, account or payment mutation permissions |

The service reloads active-account state on each operation, so deactivation takes effect for an existing session. Public user representations redact password hashes. Local database access still follows Windows user permissions; the file is not encrypted and the application is not a security boundary against a user who can edit its database.

## Payment polymorphism

```mermaid
classDiagram
    class IPayment {
      <<interface>>
      Amount
      Method
      GetMethodName()
      GetReceiptSummary()
    }
    class Payment {
      <<abstract>>
      abstract GetMethodName()
      virtual GetReceiptSummary()
    }
    IPayment <|.. Payment
    Payment <|-- CashPayment
    Payment <|-- CardPayment
    CashPayment : ReceivedAmount
    CashPayment : CalculateChange()
    CashPayment : override GetReceiptSummary()
```

`CashPayment` extends the shared virtual receipt with tendered cash and change. `CardPayment` uses the base receipt implementation. The UI iterates through `IPayment` references, and the repository reconstructs the concrete payment subtype after a restart. A request GUID plus tender suffix protects against duplicate submissions; reuse with different payment amounts is rejected.

## Verification and packaging

The xUnit suite uses fresh, on-disk SQLite databases rather than a mocked SQL provider. It covers business outcomes, authorization, failed writes, stale revisions, repeated payment requests and backup reconstruction. A fixed `TimeProvider` makes lockout and reservation tests deterministic.

The STA rendering harness opens every page, the first-run/login view and payment/product dialogs using synthetic data. It does not add a login bypass to the shipped application. Screenshots are reproducible via `scripts/verify.ps1` and use the same compiled views as the application.

The GitHub workflow builds with warnings as errors, runs tests and the Windows rendering checks, then publishes a self-contained Windows x64 ZIP and checksum. This repository defines CI; a successful remote CI run must be confirmed after pushing.

References: [Microsoft.Data.Sqlite transactions](https://learn.microsoft.com/dotnet/standard/data/sqlite/transactions), [online backups](https://learn.microsoft.com/dotnet/standard/data/sqlite/backup), [xUnit v3](https://xunit.net/docs/getting-started/v3/getting-started).
