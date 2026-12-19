# Relational Blog API

**[English](#english)** | **[Azərbaycanca](#azərbaycanca)**

## English

A PostgreSQL-backed REST API modeling relational data (**Users → Posts → Comments** and **many-to-many Tags**) built with **.NET 10**, **ASP.NET Core Web API**, **Entity Framework Core 10**, and **FluentValidation** (NV ProjectLab — Backend Task 4).

Focuses on clean relational schema design, cascading deletes, automatic request validation with **RFC 7807 `ValidationProblemDetails`**, and consistent global error handling across all endpoints.

## Entity Relationship Diagram

```mermaid
erDiagram
    USERS ||--o{ POSTS : "authors (1:N, CASCADE)"
    USERS ||--o{ COMMENTS : "writes (1:N, CASCADE)"
    POSTS ||--o{ COMMENTS : "has (1:N, CASCADE)"
    POSTS ||--o{ POST_TAGS : "tagged with (N:M)"
    TAGS ||--o{ POST_TAGS : "applied to (N:M)"

    USERS {
        uuid id PK
        varchar(30) username UK
        varchar(255) email UK
        varchar(100) display_name
        varchar(500) bio
    }
    POSTS {
        uuid id PK
        uuid author_id FK
        varchar(150) title
        varchar(200) slug UK
        text content
        varchar(20) status
    }
    COMMENTS {
        uuid id PK
        uuid post_id FK
        uuid author_id FK
        varchar(2000) body
    }
    TAGS {
        uuid id PK
        varchar(30) name UK
        varchar(40) slug UK
    }
    POST_TAGS {
        uuid post_id PK,FK
        uuid tag_id PK,FK
    }
```

## Features

- **Relational Data Model**: `Users 1:N Posts`, `Posts 1:N Comments`, `Users 1:N Comments`, and `Posts N:M Tags` via `post_tags` join table with `ON DELETE CASCADE` foreign keys and unique constraints.
- **FluentValidation Pipeline**: Global `FluentValidationFilter` validates all DTOs and query parameters automatically, returning structured RFC 7807 `ValidationProblemDetails` (`400 Bad Request`).
- **Centralized Error Handling**: `GlobalExceptionMiddleware` translates domain and unexpected errors into consistent `application/problem+json` responses (`400`, `404`, `409`, `500`) with `traceId`.
- **Automatic Slug Generation & Tag Upserting**: Unique URL slugs for posts/tags; passing tag names on post create/update automatically creates missing tags and replaces associations cleanly.
- **Filtering & Pagination**: `GET /api/posts` supports `authorId`, `tag`, `status` (`Draft` / `Published`), `page`, and `pageSize`.
- **Interactive Docs**: OpenAPI v1 (`/openapi/v1.json`), **Scalar UI** (`/scalar/v1`), and **Swagger UI** (`/swagger`).

## Tech Stack

- **.NET 10** (`net10.0`) — ASP.NET Core Web API
- **Entity Framework Core 10** + **Npgsql** (PostgreSQL)
- **FluentValidation 12**
- **OpenAPI** + **Scalar.AspNetCore** + **Swashbuckle Swagger UI**
- **Docker** & **Docker Compose** (PostgreSQL 18 + API)
- **xUnit** + **Microsoft.AspNetCore.Mvc.Testing** + EF Core InMemory
- **Postman Collection** (`postman/BlogApi.postman_collection.json`)

## Project Structure

```text
task-4-blog-api/
├── BlogApi.sln
├── src/BlogApi/
│   ├── Controllers/
│   │   ├── UsersController.cs
│   │   ├── PostsController.cs
│   │   ├── CommentsController.cs
│   │   └── TagsController.cs
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   ├── DesignTimeDbContextFactory.cs
│   │   └── Migrations/
│   ├── DTOs/
│   ├── Exceptions/
│   ├── Filters/FluentValidationFilter.cs
│   ├── Middleware/GlobalExceptionMiddleware.cs
│   ├── Models/
│   ├── Properties/launchSettings.json
│   ├── Services/
│   ├── Utils/SlugHelper.cs
│   ├── Validators/
│   ├── Program.cs
│   └── appsettings.json
├── tests/BlogApi.Tests/
│   ├── CustomWebApplicationFactory.cs
│   └── BlogApiTests.cs
├── postman/BlogApi.postman_collection.json
├── Dockerfile
├── docker-compose.yml
├── .dockerignore
├── .env.example
├── .gitignore
├── dotnet-tools.json
└── README.md
```

## Quick Start

Both Docker and local execution expose the API at **`http://localhost:5082`**.

### Option A: Run with Docker Compose (Recommended)

Starts PostgreSQL 18, waits for database health, automatically runs EF Core migrations (`AUTO_MIGRATE=true`), seeds starter sample data (`SEED_DATA=true`: 3 users, 4 posts, 5 tags, 5 comments — only when empty), and starts the API:

```bash
docker compose up --build
```

*(If port `5432` is already in use on your machine, run with `POSTGRES_PORT=5433 docker compose up --build`.)*

Stop and remove containers:

```bash
docker compose down
```

### Option B: Run Locally (.NET 10 SDK + PostgreSQL)

1. If your local PostgreSQL uses a custom port or password, create `src/BlogApi/appsettings.Development.json` (excluded from Git via `.gitignore`) or set `ConnectionStrings__DefaultConnection` (see [`.env.example`](.env.example)):

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=blog_api;Username=postgres;Password=your-password"
     }
   }
   ```

2. Restore tools and apply migrations to your local PostgreSQL database (`blog_api`):

   ```bash
   dotnet tool restore
   dotnet ef database update --project src/BlogApi --startup-project src/BlogApi
   ```

3. Run the API (automatically opens Scalar UI at `http://localhost:5082/scalar/v1`):

   ```bash
   dotnet run --project src/BlogApi
   ```

## Interactive Docs & Postman

- **Scalar UI (default launch URL):** `http://localhost:5082/scalar/v1`
- **Swagger UI:** `http://localhost:5082/swagger`
- **OpenAPI JSON:** `http://localhost:5082/openapi/v1.json`
- **Postman Collection:** Import [`postman/BlogApi.postman_collection.json`](postman/BlogApi.postman_collection.json) — test scripts automatically save `userId`, `postId`, `commentId`, and `tagSlug`.

## Validation Rules

- **User**: `username` 3–30 chars (`a-z`, `0-9`, `_`, `-`), valid unique `email` (max 255), `displayName` 2–100 chars, optional `bio` max 500 chars.
- **Post**: valid `authorId` (must exist), `title` 5–150 chars, `content` 10–10,000 chars, `status` (`Draft` | `Published`), optional `tags` (max 5 tags, 2–30 chars each).
- **Comment**: valid `postId` and `authorId` (both must exist), `body` 2–2,000 chars.
- **Tag**: `name` 2–30 chars (`a-z`, `0-9`, spaces, `_`, `-`), unique.
- **Post Query**: `page` 1–10,000, `pageSize` 1–50.

## API Endpoints

| Method | Endpoint | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | API and PostgreSQL health check | `200`, `503` |
| `POST` | `/api/users` | Create a new user | `201`, `400`, `409` |
| `GET` | `/api/users` | List all users with post and comment counts | `200` |
| `GET` | `/api/users/{id}` | Get user details by ID | `200`, `404` |
| `PUT` | `/api/users/{id}` | Update user display name and bio | `200`, `400`, `404` |
| `DELETE` | `/api/users/{id}` | Delete user (cascades posts and comments) | `204`, `404` |
| `GET` | `/api/users/{id}/posts` | List all posts authored by a user | `200`, `404` |
| `POST` | `/api/posts` | Create a post (auto-creates/attaches tags) | `201`, `400`, `404` |
| `GET` | `/api/posts` | List posts (`?authorId=&tag=&status=&page=&pageSize=`) | `200`, `400` |
| `GET` | `/api/posts/{id}` | Get full post with author, tags, and comments | `200`, `404` |
| `PUT` | `/api/posts/{id}` | Update post details, status, and tags | `200`, `400`, `404` |
| `DELETE` | `/api/posts/{id}` | Delete post (cascades comments and tag links) | `204`, `404` |
| `POST` | `/api/posts/{postId}/comments` | Add a comment to a post | `201`, `400`, `404` |
| `GET` | `/api/posts/{postId}/comments` | List all comments on a post | `200`, `404` |
| `PUT` | `/api/comments/{id}` | Update a comment body | `200`, `400`, `404` |
| `DELETE` | `/api/comments/{id}` | Delete a comment | `204`, `404` |
| `POST` | `/api/tags` | Create a new tag | `201`, `400`, `409` |
| `GET` | `/api/tags` | List all tags with post counts | `200` |
| `GET` | `/api/tags/{slug}/posts` | List all posts with the specified tag slug | `200`, `404` |

## Request & Error Examples

### Create Post — `POST /api/posts`

Request:
```json
{
  "authorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Building Relational APIs with EF Core",
  "content": "This article covers modeling Users, Posts, Comments, and Tags in PostgreSQL.",
  "status": "Published",
  "tags": ["dotnet", "postgresql", "ef core"]
}
```

### Validation Error (`400 Bad Request`, `application/problem+json`)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation Failed",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/users",
  "errors": {
    "Username": ["Username may only contain letters, numbers, underscores, and hyphens."],
    "Email": ["'Email' is not a valid email address."],
    "DisplayName": ["'Display Name' must be between 2 and 100 characters. You entered 1 characters."]
  },
  "traceId": "00-..."
}
```

## Running Tests

```bash
dotnet test
```

The integration test suite (`tests/BlogApi.Tests`) covers health checks, OpenAPI/Swagger/Scalar docs endpoints, user CRUD & uniqueness conflicts, FluentValidation `ValidationProblemDetails` responses, relational posts/tags creation & replacement, post filtering/pagination, comments full lifecycle, missing foreign keys (`404`), and cascading deletes (`User → Posts → Comments`).

---

## Azərbaycanca

**.NET 10**, **ASP.NET Core Web API**, **Entity Framework Core 10**, **PostgreSQL** və **FluentValidation** ilə qurulmuş əlaqəli (relational) Blog REST API-si (**Users → Posts → Comments** və **çoxdan-çoxa Tags**) (NV ProjectLab — Backend Tapşırıq 4).

Təmiz əlaqəli verilənlər bazası dizaynı, kaskad silmə (`ON DELETE CASCADE`), avtomatik sorğu validasiyası (**RFC 7807 `ValidationProblemDetails`**) və bütün endpoint-lərdə vahid xəta idarəetməsinə fokuslanır.

### Əsas Xüsusiyyətlər

- **Əlaqəli Verilənlər Modeli**: `Users 1:N Posts`, `Posts 1:N Comments`, `Users 1:N Comments` və `Posts N:M Tags` (`post_tags` əlaqə cədvəli ilə), unique indekslər və `ON DELETE CASCADE` xarici açarlar (FK).
- **FluentValidation Boru Xətti**: Qlobal `FluentValidationFilter` bütün DTO və sorğu parametrlərini avtomatik yoxlayır və strukturlaşdırılmış `400 ValidationProblemDetails` (`errors` obyekti ilə) qaytarır.
- **Mərkəzləşdirilmiş Xəta İdarəetməsi**: `GlobalExceptionMiddleware` bütün xətaları `application/problem+json` formatında (`400`, `404`, `409`, `500`) və `traceId` ilə qaytarır.
- **Avtomatik Slug və Tag İdarəetməsi**: Yazılar və etiketlər üçün unikal URL slug-ları; yazı yaradarkən və ya yeniləyərkən olmayan tag-lər avtomatik yaradılır və əlaqələr təmiz şəkildə yenilənir.
- **Filtrləmə və Səhifələmə**: `GET /api/posts` endpoint-i `authorId`, `tag`, `status` (`Draft` / `Published`), `page` və `pageSize` parametrlərini dəstəkləyir.
- **İnteraktiv Sənədlər**: OpenAPI v1 (`/openapi/v1.json`), **Scalar UI** (`/scalar/v1`) və **Swagger UI** (`/swagger`).

### İstifadə Olunan Texnologiyalar

- **.NET 10** (`net10.0`) — ASP.NET Core Web API
- **Entity Framework Core 10** + **Npgsql** (PostgreSQL)
- **FluentValidation 12**
- **OpenAPI** + **Scalar.AspNetCore** + **Swashbuckle Swagger UI**
- **Docker** & **Docker Compose** (PostgreSQL 18 + API)
- **xUnit** + **Microsoft.AspNetCore.Mvc.Testing** + EF Core InMemory
- **Postman Collection** (`postman/BlogApi.postman_collection.json`)

### Sürətli Başlatma

Həm Docker, həm də lokal rejimdə API **`http://localhost:5082`** ünvanında işləyir.

#### Variant A: Docker Compose ilə (Tövsiyə olunur)

PostgreSQL 18-i başladır, bazanın hazır olmasını gözləyir, EF Core migration-larını avtomatik tətbiq edir (`AUTO_MIGRATE=true`), baza boşdursa nümunə məlumatları əlavə edir (`SEED_DATA=true`: 3 istifadəçi, 4 yazı, 5 tag, 5 şərh) və API-ni işə salır:

```bash
docker compose up --build
```

*(Əgər `5432` portu məşğuldursa: `POSTGRES_PORT=5433 docker compose up --build`.)*

Dayandırmaq üçün:

```bash
docker compose down
```

#### Variant B: Lokal İşə Salma (.NET 10 SDK + PostgreSQL)

1. Lokal PostgreSQL-iniz fərqli port və ya şifrə istifadə edirsə, `src/BlogApi/appsettings.Development.json` faylını yaradın (`.gitignore` daxilindədir, Git-ə getmir) və ya `ConnectionStrings__DefaultConnection` mühit dəyişənini təyin edin ([`.env.example`](.env.example) faylına baxın):

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=blog_api;Username=postgres;Password=your-password"
     }
   }
   ```

2. Alətləri bərpa edin və migration-ları tətbiq edin:

   ```bash
   dotnet tool restore
   dotnet ef database update --project src/BlogApi --startup-project src/BlogApi
   ```

3. API-ni başladın (brauzerdə avtomatik olaraq `http://localhost:5082/scalar/v1` açılır):

   ```bash
   dotnet run --project src/BlogApi
   ```

### İnteraktiv Sənədlər və Postman

- **Scalar UI:** `http://localhost:5082/scalar/v1`
- **Swagger UI:** `http://localhost:5082/swagger`
- **OpenAPI JSON:** `http://localhost:5082/openapi/v1.json`
- **Postman Collection:** [`postman/BlogApi.postman_collection.json`](postman/BlogApi.postman_collection.json) faylını import edin (`userId`, `postId`, `commentId` və `tagSlug` avtomatik saxlanılır). Bütün 19 sorğunu tək kliklə işlətmək üçün Postman-də **Run collection** seçimini istifadə edə bilərsiniz.

### API Endpoint-ləri

| Metod | Endpoint | Təsvir | Status Kodları |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | API və PostgreSQL bağlantı yoxlaması | `200`, `503` |
| `POST` | `/api/users` | Yeni istifadəçi yaradır | `201`, `400`, `409` |
| `GET` | `/api/users` | Bütün istifadəçiləri yazı və şərh sayları ilə siyahılayır | `200` |
| `GET` | `/api/users/{id}` | ID-yə görə istifadəçi məlumatlarını qaytarır | `200`, `404` |
| `PUT` | `/api/users/{id}` | İstifadəçinin `displayName` və `bio` məlumatlarını yeniləyir | `200`, `400`, `404` |
| `DELETE` | `/api/users/{id}` | İstifadəçini silir (yazıları və şərhləri kaskad silinir) | `204`, `404` |
| `GET` | `/api/users/{id}/posts` | İstifadəçinin yazdığı bütün yazıları qaytarır | `200`, `404` |
| `POST` | `/api/posts` | Yeni yazı yaradır (tag-ləri avtomatik yaradır/bağlayır) | `201`, `400`, `404` |
| `GET` | `/api/posts` | Yazıları filtrləyir və səhifələyir (`?authorId=&tag=&status=&page=&pageSize=`) | `200`, `400` |
| `GET` | `/api/posts/{id}` | Yazını müəllif, tag-lər və şərhlərlə birlikdə qaytarır | `200`, `404` |
| `PUT` | `/api/posts/{id}` | Yazı məlumatlarını, statusu və tag-ləri yeniləyir | `200`, `400`, `404` |
| `DELETE` | `/api/posts/{id}` | Yazını silir (şərhlər və tag əlaqələri kaskad silinir) | `204`, `404` |
| `POST` | `/api/posts/{postId}/comments` | Yazıya yeni şərh əlavə edir | `201`, `400`, `404` |
| `GET` | `/api/posts/{postId}/comments` | Yazıya aid bütün şərhləri qaytarır | `200`, `404` |
| `PUT` | `/api/comments/{id}` | Şərhin mətnini yeniləyir | `200`, `400`, `404` |
| `DELETE` | `/api/comments/{id}` | Şərhi silir | `204`, `404` |
| `POST` | `/api/tags` | Yeni tag yaradır | `201`, `400`, `409` |
| `GET` | `/api/tags` | Bütün tag-ləri yazı sayları ilə qaytarır | `200` |
| `GET` | `/api/tags/{slug}/posts` | Seçilmiş tag-ə aid bütün yazıları qaytarır | `200`, `404` |

### Testlərin İşə Salınması

```bash
dotnet test
```

İnteqrasiya testləri (`tests/BlogApi.Tests`) health yoxlamasını, OpenAPI/Swagger/Scalar sənədlərini, istifadəçi CRUD və unikal dəyər konfliktlərini, FluentValidation `ValidationProblemDetails` cavablarını, yazı/tag əlaqələrinin yaradılması və yenilənməsini, filtrləmə/səhifələməni, şərh lifecycle-ını, olmayan FK yoxlamalarını (`404`) və kaskad silməni (`User → Posts → Comments`) əhatə edir.
