# VyshBuild (ВышBuild)

![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=flat-square)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?style=flat-square&logo=postgresql&logoColor=white)
![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?style=flat-square&logo=docker&logoColor=white)

A microservice backend built with **ASP.NET Core (.NET 9)** for accepting student homework submissions, storing artifacts, running automated buildability checks, and viewing assignment reports.

---

## Features

- **Single Entry Point (API Gateway)** — orchestrates submission upload and subsequent verification in a single request.
- **Isolated Services & Databases** — follows the *Database-per-Service* pattern: each service owns its own PostgreSQL database and communicates with others exclusively over HTTP.
- **Heuristic Build Verification** — validates uploaded files and `.zip` archives for integrity, non-emptiness, and presence of source code.
- **Analytics & Web Dashboard** — provides a JSON API with aggregated assignment statistics alongside built-in HTML views for submission tables and individual build cards.
- **Fault Handling** — configured HTTP client timeouts, centralized error-handling middleware, and `submissionId` preservation when a file is stored but the analysis service is temporarily unavailable.
- **OpenAPI & Postman** — built-in OpenAPI specification and a ready-to-use Postman collection for testing all endpoints.

---

## Architecture

```mermaid
flowchart LR
    Client(["Client / Browser"]) -->|HTTP :8080| GW["Gateway"]

    GW -->|"POST /api/submissions"| FS["FileStoringService"]
    GW -->|"POST /api/analysis<br/>GET /api/assignments/.../reports<br/>GET /api/reports/..."| FA["FileAnalysisService"]

    FA -->|"GET /api/files/{fileId}"| FS

    FS --> DB1[("PostgreSQL<br/>storing_db")]
    FS --> Vol[("Docker Volume<br/>/app/storage")]
    FA --> DB2[("PostgreSQL<br/>analysis_db")]
```

| Service | Responsibility | Storage |
| :--- | :--- | :--- |
| **Gateway** (`src/Gateway`) | Routing, submission workflow orchestration, HTML dashboard, downstream error handling | — |
| **FileStoringService** (`src/FileStoringService`) | File upload/download and submission metadata persistence | `storing_db` (PostgreSQL) + `/app/storage` |
| **FileAnalysisService** (`src/FileAnalysisService`) | Artifact download, buildability analysis (`BuildAnalyzer`), report persistence | `analysis_db` (PostgreSQL) |

---

## Tech Stack

- **Platform:** .NET 9, ASP.NET Core Web API
- **Database & ORM:** PostgreSQL 16, Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **API Docs:** `Microsoft.AspNetCore.OpenApi`
- **Infrastructure:** Docker, Docker Compose

---

## Quick Start

### Prerequisites
- [Docker](https://docs.docker.com/get-docker/) and Docker Compose

### Running

```bash
docker compose up --build
```

Once started, the services are accessible through the Gateway on port `8080`:

- **API Gateway:** `http://localhost:8080`
- **OpenAPI Spec:** `http://localhost:8080/openapi/v1.json`
- **Assignment HTML Summary:** `http://localhost:8080/assignments/{assignmentId}/view` (e.g., `http://localhost:8080/assignments/hw-1/view`)

### Stopping

```bash
docker compose down
```

> To wipe the databases and stored files as well, add the `-v` flag: `docker compose down -v`.

---

## API & Routes

### Main Gateway Endpoints

| Method | Path | Description |
| :--- | :--- | :--- |
| `POST` | `/api/submissions` | Uploads a submission (`multipart/form-data`: `studentName`, `assignmentId`, `file`) and triggers analysis. Returns `201 Created` with submission metadata and the build report. |
| `GET` | `/api/assignments/{assignmentId}/reports` | Returns assignment summary (`totalSubmissions`, `successCount`, `failedCount`, and the list of reports). |
| `GET` | `/assignments/{assignmentId}/view` | HTML page displaying a summary table of submissions for an assignment. |
| `GET` | `/reports/{reportId}/card` | HTML card for a specific build report. |
| `GET` | `/openapi/v1.json` | OpenAPI specification of the Gateway. |

### Request Examples (`curl`)

**Submit a work:**
```bash
curl -X POST http://localhost:8080/api/submissions \
  -F "studentName=Ivanov Ivan" \
  -F "assignmentId=hw-1" \
  -F "file=@archive.zip"
```

**Fetch assignment reports:**
```bash
curl http://localhost:8080/api/assignments/hw-1/reports
```

A ready-to-use Postman collection is also included in the repository: [`postman/VyshBuild.postman_collection.json`](postman/VyshBuild.postman_collection.json).

---

## Build Verification & Fault Tolerance

### `BuildAnalyzer` Rules
1. **Empty file (0 bytes)** → `Failed`.
2. **Non-`.zip` file** (non-empty) → `Success`.
3. **`.zip` archive**:
   - verifies archive integrity and readability;
   - checks that it contains at least one file (not just empty directories);
   - ensures it contains files other than `README*` (archives containing only `README` files receive `Failed`).

### Failure Handling
`ExceptionHandlingMiddleware` in the Gateway standardizes responses when downstream services degrade:
- `503 Service Unavailable` — `FileStoringService` is unreachable, or the file was saved but `FileAnalysisService` is unavailable (returns error code `AnalysisUnavailable` along with the saved `submissionId`).
- `504 Gateway Timeout` — downstream service request timed out (`10s` for storing, `15s` for analysis).
- `502 Bad Gateway` — downstream internal error (`5xx`) or invalid/empty JSON response.

---

## Project Structure

```text
.
├── docker-compose.yml
├── VyshBuild.sln
├── postman/
│   └── VyshBuild.postman_collection.json
└── src/
    ├── Gateway/                 # API Gateway, HTML dashboard, error-handling middleware
    ├── FileStoringService/      # File storage and submission metadata
    └── FileAnalysisService/     # Archive analysis and BuildReport persistence
```
