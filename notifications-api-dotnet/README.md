# Notification delivery API

A small HTTP API that manages and delivers notifications across email, SMS, and push channels.

## Install

```
dotnet restore
```

## Run

```
dotnet run
```

Starts the HTTP server on port 3000.

NOTE: The server pre-populates in-memory storage with a few sample notifications on startup.

## Endpoints

### POST /notifications

Create a notification.

```
curl -X POST http://localhost:3000/notifications \
  -H "Content-Type: application/json" \
  -d '{"message":"Hello","targetChannels":[{"type":"email","value":"user@example.com"}]}'
```

### GET /notifications

List all notifications.

```
curl http://localhost:3000/notifications
```

### GET /notifications/:id

Fetch a single notification by id. Returns 404 if not found.

```
curl http://localhost:3000/notifications/1
```

### PUT /notifications/:id

Update a notification. Returns 404 if not found.

```
curl -X PUT http://localhost:3000/notifications/1 \
  -H "Content-Type: application/json" \
  -d '{"message":"Updated message"}'
```

### POST /notifications/:id/send

Send a single notification. Returns 404 if not found.

```
curl -X POST http://localhost:3000/notifications/1/send
```

### POST /notifications/send-bulk

Send all pending notifications.

```
curl -X POST http://localhost:3000/notifications/send-bulk
```

## Screening submission notes (Moshe Ogalbo)

### Issues found in the codebase

- `Storage.FindById` scanned the full in-memory list on every lookup (O(n)), which is unnecessary for a small API but makes the access pattern harder to reason about as data grows.
- Channel type strings (`"email"`, `"sms"`, `"push"`) were duplicated across `Storage`, `Processor`, and seed data, increasing the risk of typos and inconsistent comparisons.
- `NotificationProcessor` was constructed with `new` in `Program.cs`, which made logging and testing harder than using the built-in DI container.
- The send flow used a long `if / else if` chain for channel dispatch; it worked, but adding a channel would require touching multiple branches.
- `PUT /notifications/{id}` did not guard against a null/empty JSON body; deserializing `null` could throw at runtime instead of returning a clear client error.
- There was no structured logging around create, send, or bulk-send, which made local debugging depend on attaching a debugger or adding temporary prints.

### Improvements implemented

- Added `ChannelTypes` constants and used them in storage seeding and SMS segment detection.
- Indexed notifications by id (`Dictionary<int, Notification>`) while keeping the existing list for enumeration APIs.
- Registered `NotificationProcessor` and shared `JsonSerializerOptions` via DI; routes receive them from the container.
- Replaced the channel `if` chain with a dispatch map (`Dictionary<string, Func<...>>`) keyed by channel type.
- Added `ILogger` usage for create, failed sends, successful sends, and bulk-send batch size.
- Return `400` with `{ "error": "invalid body" }` when PUT receives a null deserialized body.
- Kept all route paths, request/response shapes, and delivery semantics unchanged (still sends only the first target channel; provider folder untouched).

### Why these improvements were chosen

- **Indexing + constants**: low-risk changes that improve clarity and performance without altering HTTP contracts.
- **DI + logging**: aligns with ASP.NET Core defaults and production operability; no new NuGet packages required.
- **Dispatch map**: reduces branching noise in `Processor` while preserving the same provider entry points and black-box `Providers/` boundary.
- **PUT validation**: fixes an actual failure mode (null body) without changing successful update behavior.

### AI tools used

- **Cursor (Claude)**: explored the repo layout, compared the .NET implementation with the TypeScript/Python versions to confirm shared behavior, ran `dotnet build` / `dotnet run`, and exercised endpoints with `curl` before and after changes.
- **Cursor Agent**: applied refactors across `Models.cs`, `Storage.cs`, `Processor.cs`, `Program.cs`, and `SmsSegmenter.cs`; verified `Providers/` was not modified.
- No AI was used to change provider simulation logic. This README section was written and reviewed manually after the code changes were complete.
