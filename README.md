# ReadTrack

[![CI](https://github.com/ddcsilva/ReadTrack/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/ddcsilva/ReadTrack/actions/workflows/ci.yml)
![ASP.NET Core 10](https://img.shields.io/badge/ASP.NET%20Core%2010-57606A?style=flat)
![JavaScript](https://img.shields.io/badge/JavaScript-57606A?style=flat)
[![MIT license](https://img.shields.io/badge/License-MIT-57606A?style=flat)](LICENSE)

ReadTrack is a personal library app for cataloging books and authors. Search your shelves by title or author, filter by genre, and see how many books and pages you have in your collection.

[Getting started](#getting-started) · [Usage](#usage) · [API reference](#api-reference) · [Tests](#tests)

![ReadTrack showing three books with illustrated covers, author names, genres, page counts and favorite controls](docs/images/biblioteca.png)

## Features

- Browse a grid of covers or switch to a list. Sort books by title, author or page count.
- Add a new author while entering a book without losing the details you have typed.
- Edit book details, reassign books to another author and remove records. The API blocks deletion of authors who still have books.
- Mark favorites and switch between light and dark themes. Favorites, theme and layout preferences stay in the current browser.

<a id="arquitetura-e-tecnologias"></a>

## Tech stack

| Component | Technology | Role |
| --- | --- | --- |
| [Web interface](ReadTrack.Api/wwwroot) | HTML, CSS, native JavaScript modules, SVG | Renders the catalog and calls the REST API |
| `Api` and `Presentation` | C#, ASP.NET Core 10, NLog, OpenAPI, Scalar | Serve the interface, register dependencies, route requests, handle errors and document the API |
| `Service` and `Service.Contracts` | C# services and interfaces | Apply catalog rules and map entities to response DTOs |
| `Repository` and `Contracts` | Entity Framework Core 10, SQLite, SQL Server | Run asynchronous queries and persist changes |
| `Entities` and `Shared` | C# models, records and validation attributes | Define entities, request constraints and response formats |
| `Tests` | xUnit, WebApplicationFactory, in-memory SQLite | Exercise the HTTP endpoints and check delivery of frontend assets |

<a id="execução-local"></a>

## Getting started

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). ASP.NET Core serves the frontend and API together, so a single command starts both.

```sh
git clone https://github.com/ddcsilva/ReadTrack.git
cd ReadTrack
dotnet restore --locked-mode
dotnet run --project ReadTrack.Api
```

Open [ReadTrack on localhost](http://localhost:5070/). With the default development profile and no SQL Server connection configured, the app creates `ReadTrack.Api/readtrack.db` on first launch. The initial library contains three books by George Orwell and J. R. R. Tolkien. Changes persist between runs.

> **Local use only.** The API has no authentication or authorization. Keep it on localhost until you have configured access controls, HTTPS and secure credential storage. Outside `Development`, the app requires SQL Server and disables the Scalar and OpenAPI endpoints.

## Usage

The interface is in Brazilian Portuguese. Search for `Orwell` to find *1984* and *A Revolução dos Bichos*. Select **Novo livro** to add a book. If the author is missing, select **Cadastrar autor** in the same form. Use the three-dot menu on a book or author to edit or delete it.

<a id="api"></a>

### Query the API

With ReadTrack running, try the same author lookup in a second terminal.

```sh
curl "http://localhost:5070/api/books?authorId=c9d4c053-49b6-410c-bc78-2d54a9991870"
```

The seeded database returns `200 OK` and a JSON array with Orwell’s two books. [ReadTrack.Api.http](ReadTrack.Api/ReadTrack.Api.http) walks through creating an author, adding a book, updating its page count, testing the deletion rule and removing the sample records.

[Try Scalar locally](http://localhost:5070/scalar/) · [OpenAPI document](http://localhost:5070/openapi/v1.json) · [Scalar screenshot](docs/images/livros.png)

<a id="rotas"></a>

### API reference

| Action | Authors | Books | Success |
| --- | --- | --- | --- |
| List | `GET /api/authors` | `GET /api/books` | `200` |
| Get by ID | `GET /api/authors/{id}` | `GET /api/books/{id}` | `200` |
| Create | `POST /api/authors` | `POST /api/books` | `201` with a `Location` header |
| Replace | `PUT /api/authors/{id}` | `PUT /api/books/{id}` | `204` |
| Delete | `DELETE /api/authors/{id}` | `DELETE /api/books/{id}` | `204` |

<details>
<summary>Pagination, input limits and error responses</summary>

- Both lists default to `page=1` and `pageSize=20`, with up to 100 items per page. The API sorts authors by name and books by title, breaking ties by ID. The optional `authorId` filter on `GET /api/books` applies before pagination.
- Authors require `name` and `mainGenre` (up to 60 characters each). The optional `writingStyle` field accepts up to 500 characters.
- Books require `title` (up to 30 characters), `genre` (up to 20), a positive integer `pageCount` and an existing `authorId`. Use `PUT` to change the author.
- Errors use **Problem Details**. Invalid input returns `400`, a missing resource returns `404` and deleting an author with books returns `409`. Reassign or remove those books before retrying.

</details>

## Technical decisions

**Protect books during author deletion.** The [author repository](ReadTrack.Repository/AuthorRepository.cs) checks for linked books in the delete statement itself. This closes the gap between a separate check and deletion, where another request could add a book that would then be deleted by the database’s cascade rule.

**Keep local setup simple.** The development profile uses SQLite with `EnsureCreated` so you can try the library without a database server. Setting `ConnectionStrings__sqlConnection` selects SQL Server instead. The [EF Core migrations](ReadTrack.Repository/Migrations) apply only to SQL Server.

### SQL Server

Stop the local app and verify the target database before applying migrations. Use an accessible SQL Server instance and an account with permission to apply the schema changes. Run these commands from the repository root in Bash. The prompt hides the connection string and keeps its value out of shell history.

```bash
read -rsp "SQL Server connection string: " ConnectionStrings__sqlConnection
export ConnectionStrings__sqlConnection
dotnet tool restore
dotnet ef database update --project ReadTrack.Repository --startup-project ReadTrack.Api
dotnet run --project ReadTrack.Api
```

To switch back to SQLite, stop the app, run `unset ConnectionStrings__sqlConnection` and restart the development profile.

<a id="testes"></a>

## Tests

Run from the repository root. Each integration test uses its own in-memory SQLite database. No running API or SQL Server instance is required.

```sh
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test -c Release --no-build
dotnet list package --vulnerable --include-transitive
```

The [integration suite](ReadTrack.Tests/CatalogApiTests.cs) covers catalog operations, filtering, pagination, validation, author–book relationships, error responses, static assets and environment-specific documentation routes. [GitHub Actions](.github/workflows/ci.yml) also checks for model changes that need a SQL Server migration.

<a id="histórico"></a>

## Origin and credits

The [first 22 commits](https://github.com/ddcsilva/ReadTrack/commits/f96735e06fdfd95dc9315d5e815862b3a49b2059) credit Danilo Silva and date from April 13–15, 2025. The original files and commit messages do not identify a course, tutorial or article as the source.

<a id="licença"></a>

ReadTrack uses the [MIT license](LICENSE). The [DM Sans font](ReadTrack.Api/wwwroot/fonts/OFL.txt) is licensed under the SIL Open Font License 1.1. Other dependencies retain their respective licenses.
