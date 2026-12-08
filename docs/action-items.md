# Action items (todos and calendar events)

Todos and calendar events are one object, `ActionItem`, owned by the Platform Core so that every domain can create them without depending on another domain. This note frames the split between the Core and the domains. It replaces `TodoItem` and `TodoList` from the legacy `home-automation` project.

## Split of responsibilities

| In the Core (`MaNoir.Core`, `MaNoir.Core.Contracts`) | In the domains (DailyLife first) |
|---|---|
| Model `ActionItem`, `ActionList`, CRUD, queries | Synchronization with Microsoft To Do, Azure DevOps, Home Assistant |
| Privacy level and owner visibility | Display: "Today" view, lists, calendar |
| Change events on NATS (`actions.item.changed`) | Reminders and notifications |
| Opaque external references (`ExternalRefs`) | Recurrence (cron or increments) and its materialization |
| `Extensions` dictionary stored without interpretation | Domain data written under a prefixed key, for example `dailylife.reminders` |

The Core does not know Microsoft, reminders or recurrence. If a rule needs one of those, it lives in a domain.

## Model

- `ActionItem`: `Type` (Todo, Event, FullDayEvent), `Status` (Todo=1, InProgress=2, Done=16), `ListId`, `OwnerUserId` (empty means the household, replacing `#MESH#`), `Label`, `Description`, `PrivacyLevel`, `DueDate` (UTC, start of an event), `Duration`, `ParentId`, `Categories`, `Participants`, `Origin`, `OriginItemData`, `ExternalRefs`, `Extensions`, `CreatedAt`, `UpdatedAt`.
- `ActionList`: `Label`, `ListType`, `OwnerUserId`, `PrivacyLevel`, `IsSystem` (cannot be deleted), `IsDeleted`, `ExternalRefs`.
- `ActionExternalRef` replaces `SyncDatas`: `ServiceId` (for example `MSTODOS`), `ItemId`, `ForUserId`, `Url`, `LastSync`.
- Dropped from the legacy model: `Schedule` and `Reminders` (domain), `ScenarioOnStart`, `ScenarioOnEnd` and `AutoActivate` (home automation, can live in `Extensions` under a `homeautomation.` key), `SourceItemId` (use `Origin` and `OriginItemData`).

## API

Routes under `api/core/system/actions`, authenticated with the Core user token:

- `GET items` with filters `listId`, `ownerUserId`, `parentId`, `type`, `status`, `dueFrom`, `dueTo`, `externalServiceId`, `externalItemId`; `GET`, `PUT`, `DELETE items/{id}`; `POST items`; `POST items/{id}/done?done=true|false`.
- `GET`, `POST lists`; `GET`, `PUT`, `DELETE lists/{id}`. The `household` system list is created on first read.

A private item or list is only returned to its owner.

## Events

Each create, update and delete publishes `ActionItemChangedMessage` on `actions.item.changed` with the item id, list id, owner and kind. Publication is best effort: a NATS failure never fails the write. Domains subscribe to it to keep their external services in sync.

## Migration of the legacy features

1. `TodoItem`, `TodoList` and `TodosController-*`: replaced by this Core slice.
2. `Clara/Todos/MSTodosSync.cs`: becomes a DailyLife connector that reads and writes through the API and listens to `actions.item.changed`. It stores the Microsoft identifiers in `ExternalRefs`.
3. `Manoir.DailyLife` PR #3 (`TaskList` and `Task`): to be rebased on this API once merged. Its ordering rule (urgent, overdue, then nearest due date) stays in DailyLife.

## Open points

- Authorization zones: today any signed-in user can call the API, with owner visibility only.
- Deleting a list deletes its items without publishing one event per item.
