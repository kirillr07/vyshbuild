# ВышBuild

![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=flat-square)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?style=flat-square&logo=postgresql&logoColor=white)
![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?style=flat-square&logo=docker&logoColor=white)

Микросервисный backend на **ASP.NET Core (.NET 9)** для приёма студенческих работ, хранения артефактов, автоматической проверки их на собираемость и просмотра отчётов по заданиям.

---

## Возможности

- **Единая точка входа (API Gateway)** — оркестрация загрузки работы и её последующей проверки через один запрос.
- **Изолированные сервисы и БД** — паттерн *Database-per-Service*: каждый сервис работает со своей базой PostgreSQL и общается с другими только по HTTP.
- **Эвристическая проверка сборок** — валидация загруженных файлов и `.zip`-архивов на целостность, непустоту и наличие исходного кода.
- **Аналитика и веб-дашборд** — JSON API со сводной статистикой по заданию и встроенные HTML-страницы для просмотра таблицы сдач и карточек отдельных билдов.
- **Обработка отказов** — таймауты HTTP-клиентов, централизованный middleware перехвата ошибок и сохранение `submissionId`, если файл уже загружен, но сервис анализа временно недоступен.
- **OpenAPI и Postman** — встроенная OpenAPI-схема и готовая Postman-коллекция для быстрого тестирования всех сценариев.

---

## Архитектура

```mermaid
flowchart LR
    Client(["Клиент / Браузер"]) -->|HTTP :8080| GW["Gateway"]

    GW -->|"POST /api/submissions"| FS["FileStoringService"]
    GW -->|"POST /api/analysis<br/>GET /api/assignments/.../reports<br/>GET /api/reports/..."| FA["FileAnalysisService"]

    FA -->|"GET /api/files/{fileId}"| FS

    FS --> DB1[("PostgreSQL<br/>storing_db")]
    FS --> Vol[("Docker Volume<br/>/app/storage")]
    FA --> DB2[("PostgreSQL<br/>analysis_db")]
```

| Сервис | Назначение | Хранилище |
| :--- | :--- | :--- |
| **Gateway** (`src/Gateway`) | Маршрутизация, оркестрация сдачи работ, HTML-дашборд, обработка ошибок downstream-сервисов | — |
| **FileStoringService** (`src/FileStoringService`) | Загрузка и выдача файлов, хранение метаданных сдач | `storing_db` (PostgreSQL) + `/app/storage` |
| **FileAnalysisService** (`src/FileAnalysisService`) | Скачивание артефактов, проверка на собираемость (`BuildAnalyzer`), хранение отчётов | `analysis_db` (PostgreSQL) |

---

## Технологический стек

- **Платформа:** .NET 9, ASP.NET Core Web API
- **БД и ORM:** PostgreSQL 16, Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Документация API:** `Microsoft.AspNetCore.OpenApi`
- **Инфраструктура:** Docker, Docker Compose

---

## Быстрый старт

### Требования
- [Docker](https://docs.docker.com/get-docker/) и Docker Compose

### Запуск

```bash
docker compose up --build
```

После запуска сервисы будут доступны через Gateway на порту `8080`:

- **API Gateway:** `http://localhost:8080`
- **OpenAPI-схема:** `http://localhost:8080/openapi/v1.json`
- **HTML-сводка по заданию:** `http://localhost:8080/assignments/{assignmentId}/view` (например, `http://localhost:8080/assignments/hw-1/view`)

### Остановка

```bash
docker compose down
```

> Для полной очистки баз данных и загруженных файлов добавьте флаг `-v`: `docker compose down -v`.

---

## API и маршруты

### Основные эндпоинты Gateway

| Метод | Путь | Описание |
| :--- | :--- | :--- |
| `POST` | `/api/submissions` | Загрузка работы (`multipart/form-data`: `studentName`, `assignmentId`, `file`) и запуск анализа. Возвращает `201 Created` с метаданными сдачи и отчётом. |
| `GET` | `/api/assignments/{assignmentId}/reports` | Сводка по заданию (`totalSubmissions`, `successCount`, `failedCount` и список отчётов). |
| `GET` | `/assignments/{assignmentId}/view` | HTML-страница со сводной таблицей сдач по заданию. |
| `GET` | `/reports/{reportId}/card` | HTML-карточка конкретного отчёта о сборке. |
| `GET` | `/openapi/v1.json` | OpenAPI-спецификация сервиса. |

### Примеры запросов (`curl`)

**Отправка работы:**
```bash
curl -X POST http://localhost:8080/api/submissions \
  -F "studentName=Ivanov Ivan" \
  -F "assignmentId=hw-1" \
  -F "file=@archive.zip"
```

**Получение отчётов по заданию:**
```bash
curl http://localhost:8080/api/assignments/hw-1/reports
```

Также в репозитории доступна готовая Postman-коллекция: [`postman/VyshBuild.postman_collection.json`](postman/VyshBuild.postman_collection.json).

---

## Проверка на собираемость и отказоустойчивость

### Логика `BuildAnalyzer`
1. **Пустой файл (0 байт)** → `Failed`.
2. **Не `.zip` файл** (непустой) → `Success`.
3. **`.zip`-архив**:
   - проверка корректности и целостности архива;
   - наличие хотя бы одного файла внутри (не только пустые директории);
   - наличие файлов, отличных от `README*` (архив только с `README` получает статус `Failed`).

### Поведение при сбоях
`ExceptionHandlingMiddleware` на уровне Gateway унифицирует ответы при деградации внутренних сервисов:
- `503 Service Unavailable` — недоступен `FileStoringService`, либо файл уже сохранён, но недоступен `FileAnalysisService` (в ответе с кодом `AnalysisUnavailable` возвращается сохранённый `submissionId`).
- `504 Gateway Timeout` — превышен таймаут ожидания ответа от внутреннего сервиса (`10s` для хранения, `15s` для анализа).
- `502 Bad Gateway` — внутренняя ошибка (`5xx`) или некорректный ответ downstream-сервиса.

---

## Структура проекта

```text
.
├── docker-compose.yml
├── VyshBuild.sln
├── postman/
│   └── VyshBuild.postman_collection.json
└── src/
    ├── Gateway/                 # API Gateway, дашборд, middleware обработки ошибок
    ├── FileStoringService/      # Хранение файлов и метаданных сдач
    └── FileAnalysisService/     # Анализ архивов и хранение BuildReport
```
