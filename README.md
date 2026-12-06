# ВышBuild

Учебный микросервисный backend-сервис для приёма домашних работ и базовой проверки их на собираемость.

## Архитектура

Система состоит из трёх сервисов на ASP.NET Core (.NET 9) и двух отдельных баз данных PostgreSQL (по одной на каждый сервис):

1. **Gateway** (`src/Gateway`)
   Единая точка входа для клиентов (порт `8080`). Принимает внешние запросы, оркестрирует сценарий сдачи работы, проксирует запросы на получение отчётов, отдаёт HTML-страницы с визуализацией и перехватывает ошибки внутренних сервисов.

2. **FileStoringService** (`src/FileStoringService`)
   Отвечает только за хранение загруженных файлов на диске (в Docker volume `/app/storage`) и сохранение метаданных сдач в своей БД (`storing_db` в контейнере `postgres-storing`).

3. **FileAnalysisService** (`src/FileAnalysisService`)
   Отвечает только за проверку файлов и хранение отчётов о проверке (`BuildReport`) в своей БД (`analysis_db` в контейнере `postgres-analysis`).

Внутренние сервисы не имеют доступа к базам данных и файлам друг друга напрямую - всё взаимодействие идёт только синхронно по HTTP.

## User Flow

### 1. Сдача работы (студент)
1. Студент отправляет `POST /api/submissions` в Gateway с полями `studentName`, `assignmentId` и файлом `file`.
2. Система сохраняет файл и запись о сдаче, сразу запускает проверку и возвращает клиенту метаданные сдачи и готовый отчёт (`Success` или `Failed`).

### 2. Просмотр аналитики (преподаватель)
1. Преподаватель запрашивает `GET /api/assignments/{assignmentId}/reports` через Gateway.
2. Gateway возвращает JSON со счётчиками (`totalSubmissions`, `successCount`, `failedCount`) и списком всех отчётов по заданию.
3. Дополнительно в браузере доступны простые HTML-страницы:
   - `GET /assignments/{assignmentId}/view` - таблица сдач по заданию со статусами и ссылками на отчёты.
   - `GET /reports/{reportId}/card` - карточка конкретного билда.

## Технические сценарии обмена между сервисами

### Сценарий сдачи работы
1. Клиент отправляет `POST /api/submissions` (multipart/form-data) на `Gateway`.
2. `Gateway` пересылает файл и метаданные в `FileStoringService` (`POST /api/submissions`).
3. `FileStoringService` сохраняет файл на диск под уникальным именем, записывает сдачу в `storing_db` и возвращает `submissionId` и `fileId`.
4. `Gateway` отправляет запрос на анализ в `FileAnalysisService` (`POST /api/analysis`) с `submissionId`, `fileId`, `studentName` и `assignmentId`.
5. `FileAnalysisService` скачивает файл из `FileStoringService` по HTTP (`GET /api/files/{fileId}`), прогоняет проверку, сохраняет `BuildReport` в `analysis_db` и возвращает отчёт в `Gateway`.
6. `Gateway` возвращает клиенту ответ `201 Created` с объединённым JSON (`submission` и `report`).

### Сценарий просмотра отчётов
1. Клиент запрашивает `GET /api/assignments/{assignmentId}/reports` на `Gateway`.
2. `Gateway` вызывает `GET /api/assignments/{assignmentId}/reports` у `FileAnalysisService` и возвращает результат клиенту.

### Обработка отказов
Для HTTP-клиентов в `Gateway` настроены таймауты и общий обработчик ошибок (`ExceptionHandlingMiddleware`):
- Если недоступен `FileStoringService`, клиент получает `503 Service Unavailable` с JSON-описанием проблемы.
- Если файл уже сохранился в `FileStoringService`, но упал или не отвечает `FileAnalysisService`, клиент получает `503 Service Unavailable` с кодом `AnalysisUnavailable` и сохранённым `submissionId`.
- При таймауте внутреннего сервиса возвращается `504 Gateway Timeout`, при внутренней ошибке сервиса - `502 Bad Gateway`.

## Алгоритм проверки на сборку

Проверка реализована в классе `BuildAnalyzer` в `FileAnalysisService` по минимальным эвристическим правилам:
1. Если размер файла равен 0 байт - проверка завершается со статусом `Failed`.
2. Если загружен не `.zip` файл (и он не пустой) - проверка завершается со статусом `Success`.
3. Если загружен `.zip` архив:
   - проверяется, что архив не повреждён и корректно открывается;
   - проверяется, что внутри есть хотя бы один файл (не пустой архив и не только пустые папки);
   - проверяется, что в архиве не только файлы, начинающиеся с `README` (если только `README`, ставится `Failed`).
4. Если все проверки пройдены, отчёт получает статус `Success` с количеством найденных файлов в деталях.

## Запуск проекта

Из корня репозитория выполните:

```bash
docker compose up --build
```

После запуска API Gateway принимает запросы по базовому адресу `http://localhost:8080` (корневой путь `/` не используется, поэтому нужно обращаться по конкретным эндпоинтам ниже).

Полезные адреса:
- OpenAPI-схема Gateway: `http://localhost:8080/openapi/v1.json`
- HTML-сводка по заданию (пример для `hw-1`): `http://localhost:8080/assignments/hw-1/view`

Остановка контейнеров:

```bash
docker compose down
```

## Примеры проверки через curl и Postman

В репозитории лежит готовая Postman-коллекция: `postman/VyshBuild.postman_collection.json`. Её можно импортировать в Postman через кнопку Import и сразу протестировать основные сценарии.

Быстрая проверка через `curl`:

```bash
# Отправка работы
curl -X POST http://localhost:8080/api/submissions \
  -F "studentName=Ivanov Ivan" \
  -F "assignmentId=hw-1" \
  -F "file=@archive.zip"

# Получение сводки по заданию
curl http://localhost:8080/api/assignments/hw-1/reports

# Проверка поведения при падении сервиса анализа
docker compose stop file-analysis
curl -i -X POST http://localhost:8080/api/submissions \
  -F "studentName=Test Fail" \
  -F "assignmentId=hw-1" \
  -F "file=@archive.zip"
docker compose start file-analysis
```

## Роль ИИ

При выполнении работы использовался ИИ-ассистент для:
- разбора требований задания;
- помощь с проектированием контрактов синхронного HTTP-взаимодействия;
- генерации `Dockerfile` и `docker-compose.yml`;
- помощь с составлением VyshBuild.postman_collection.json
- помощи в реализации Gateway/Controllers/DashboardController.cs для генерации html-страницы отчёта

Что сделано самостоятельно:
- Проектирование архитектуры, разделение на `Gateway`, `FileStoringService` и `FileAnalysisService`
- Реализация сервисов хранения и анализа, загрузка и выдача файлов, алгоритм эвристической проверки,
- Реализация Gateway и обработки ошибок
- Проверка сборки и запуска всей системы через docker compose