# ActorApi

A .NET 10 RESTful API that scrapes the top actors from IMDb and Rotten Tomatoes, stores them in an in-memory database, and exposes full CRUD management endpoints.

---

## Architecture

```
ActorApi/
├── src/
│   ├── ActorApi.Api           – Controllers, Auth, Program.cs
│   ├── ActorApi.Domain        – Entities, DTOs, Interfaces, Exceptions
│   └── ActorApi.Infrastructure – Scrapers, Repository, ActorService, Seeder
```

**Key design patterns:**
- **Strategy** – `IActorScraperProvider` allows adding any new data source (IMDB, Rotten Tomatoes, TMDB, …) by implementing one interface and one DI registration line.
- **Repository** – `IActorRepository` abstracts the in-memory store; swap to EF Core later with zero changes to the service layer.
- **DTO projection** – list endpoint returns `ActorListDto` (id + name only); detail endpoint returns `ActorDetailsDto` (full model).

---

## Setup

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Playwright Chromium (used to bypass IMDB's WAF challenge)

### Install Playwright browsers (first-time only)
```bash
dotnet tool install --global Microsoft.Playwright.CLI
playwright install chromium
```

Or via the project:
```bash
dotnet build
pwsh src/ActorApi.Api/bin/Debug/net10.0/playwright.ps1 install chromium
```

### Run
```bash
dotnet run --project src/ActorApi.Api
```

The API starts on **http://localhost:5000**. Swagger UI is available at http://localhost:5000/swagger.

On startup the background seeder scrapes **IMDB** (ranks 1–100) and loads **Rotten Tomatoes** actors (ranks 101–110) into the in-memory database automatically.

---

## Authentication

All endpoints require a Bearer token. Any non-empty token is accepted (the assignment uses opaque Splitit sandbox tokens, not JWTs).

Obtain a token from the Splitit identity server:
```bash
curl -X POST https://id.sandbox.splitit.com/connect/token \
  --data-urlencode 'grant_type=client_credentials' \
  --data-urlencode 'scope=job.assignment.api' \
  --data-urlencode 'client_id=SplititJobAssignment' \
  --data-urlencode 'client_secret=kH1kyMSQ3ZB21qkUS1TtsHU24XnzPVQdN9kC0BinCCIRpaZCJW'
```

Use the returned `access_token` in all requests:
```
Authorization: Bearer <token>
```

---

## API Reference

### GET /api/v1/actors — List actors (paginated)

Returns `id` and `name` only. Supports filtering by name, rank range, and provider.

**Headers (pagination):**

| Header | Default | Description                  |
|--------|---------|------------------------------|
| skip   | 0       | Number of records to skip    |
| take   | 20      | Page size (max 100)          |

**Query parameters (filters):**

| Param      | Type   | Description                        |
|------------|--------|------------------------------------|
| actorName  | string | Case-insensitive partial name match |
| minRank    | int    | Minimum rank (inclusive)           |
| maxRank    | int    | Maximum rank (inclusive)           |
| provider   | string | Filter by source (e.g. `IMDB`, `RottenTomatoes`) |

**Sample request:**
```http
GET /api/v1/actors?minRank=1&maxRank=10&take=5 HTTP/1.1
Authorization: Bearer eyJhbGc...
skip: 0
take: 5
```

**Sample response (200 OK):**
```json
{
  "Actors": [
    { "Id": "3f2a1b...", "Name": "Charles Chaplin" },
    { "Id": "7e4c2d...", "Name": "Marlon Brando" },
    { "Id": "1a9f3e...", "Name": "Laurence Olivier" },
    { "Id": "9b3c8a...", "Name": "Jack Lemmon" },
    { "Id": "4d7e2f...", "Name": "Cary Grant" }
  ],
  "TotalCount": 10,
  "HasNextPage": true,
  "HasPreviousPage": false,
  "CurrentPage": 1,
  "IsSuccess": true,
  "StatusCode": 200,
  "TraceId": "00-abc123...",
  "Errors": null
}
```

---

### GET /api/v1/actors/{id} — Get actor details

Returns the full actor model.

**Sample request:**
```http
GET /api/v1/actors/3f2a1b4c-89d2-4e1a-b3c7-1234567890ab HTTP/1.1
Authorization: Bearer eyJhbGc...
```

**Sample response (200 OK):**
```json
{
  "Actor": {
    "Id": "3f2a1b4c-89d2-4e1a-b3c7-1234567890ab",
    "Name": "Charles Chaplin",
    "Details": "Sir Charles Spencer Chaplin KBE was an English comic actor...",
    "Type": "Actor, Director, Writer",
    "Rank": 1,
    "Source": "IMDB"
  },
  "IsSuccess": true,
  "StatusCode": 200,
  "TraceId": "00-abc123...",
  "Errors": null
}
```

**Sample response (404 Not Found):**
```json
{
  "IsSuccess": false,
  "StatusCode": 404,
  "TraceId": "00-abc123...",
  "Errors": [
    { "Message": "Actor with Id 'unknown-id' was not found." }
  ]
}
```

---

### POST /api/v1/actors — Create a new actor

**Sample request:**
```http
POST /api/v1/actors HTTP/1.1
Authorization: Bearer eyJhbGc...
Content-Type: application/json

{
  "Name": "Leonardo DiCaprio",
  "Details": "American actor and film producer known for his work in biopics and period films.",
  "Type": "Actor, Producer",
  "Rank": 200,
  "Source": "Custom"
}
```

**Sample response (200 OK):**
```json
{
  "Actor": {
    "Id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
    "Name": "Leonardo DiCaprio",
    "Details": "American actor and film producer known for his work in biopics and period films.",
    "Type": "Actor, Producer",
    "Rank": 200,
    "Source": "Custom"
  },
  "IsSuccess": true,
  "StatusCode": 200,
  "TraceId": "00-abc123...",
  "Errors": null
}
```

**Sample response (400 Bad Request — validation failure):**
```json
{
  "IsSuccess": false,
  "StatusCode": 400,
  "TraceId": "00-abc123...",
  "Errors": [
    { "Code": "Name", "Message": "Name is required." },
    { "Code": "Rank", "Message": "Rank must be a positive integer (≥ 1)." }
  ]
}
```

---

### POST /api/v1/actors/{id} — Update an existing actor

Same body as create. The actor identified by `{id}` is fully replaced. Rank uniqueness is enforced — if the new rank is already held by a different actor, the request fails with 400.

**Sample request:**
```http
POST /api/v1/actors/a1b2c3d4-e5f6-7890-abcd-ef1234567890 HTTP/1.1
Authorization: Bearer eyJhbGc...
Content-Type: application/json

{
  "Name": "Leonardo DiCaprio",
  "Details": "Updated biography text.",
  "Type": "Actor, Producer, Director",
  "Rank": 200,
  "Source": "Custom"
}
```

**Sample response (400 Bad Request — duplicate rank):**
```json
{
  "IsSuccess": false,
  "StatusCode": 400,
  "TraceId": "00-abc123...",
  "Errors": [
    {
      "Code": "DUPLICATE_RANK",
      "Message": "Rank 200 is already assigned to actor 'some-other-id'."
    }
  ]
}
```

---

### DELETE /api/v1/actors/{id} — Delete an actor

**Sample request:**
```http
DELETE /api/v1/actors/a1b2c3d4-e5f6-7890-abcd-ef1234567890 HTTP/1.1
Authorization: Bearer eyJhbGc...
```

**Sample response (200 OK):**
```json
{
  "IsSuccess": true,
  "StatusCode": 200,
  "TraceId": "00-abc123...",
  "Errors": null
}
```

**Sample response (404 Not Found):**
```json
{
  "IsSuccess": false,
  "StatusCode": 404,
  "TraceId": "00-abc123...",
  "Errors": [
    { "Message": "Actor with Id 'unknown-id' was not found." }
  ]
}
```

---

### POST /api/v1/actors/upload — Submit assignment

Submits your GitHub URL and email to the Splitit sandbox upload endpoint.

**Sample request:**
```http
POST /api/v1/actors/upload HTTP/1.1
Authorization: Bearer eyJhbGc...
Content-Type: application/json

{
  "GitHubUrl": "https://github.com/your-username/ActorApi",
  "Email": "your@email.com"
}
```

---

## Multi-Provider Support

The scraper uses the **Strategy pattern**. Adding a new data source requires only:

1. Implement `IActorScraperProvider` in `ActorApi.Infrastructure/Scrapers/`
2. Register it in `DependencyInjection.cs`:
   ```csharp
   services.AddSingleton<IActorScraperProvider, YourNewProvider>();
   ```

Current providers:
| Provider        | Source tag       | Ranks   |
|-----------------|------------------|---------|
| IMDB            | `IMDB`           | 1–100   |
| Rotten Tomatoes | `RottenTomatoes` | 101–110 |

Filter by provider using the `provider` query parameter on `GET /api/v1/actors`.
