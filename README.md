# .NET Task API

An advanced-level **learning project** — I am currently learning backend development, so this is honest practice code, not a production service. Data is in memory and resets on restart.

## Features

- JWT auth concept: `POST /api/auth/login` issues an HS256 token; writes require `Authorization: Bearer <token>`
- Validation: title 3–100 chars, `priority` in `low|medium|high` (422 with details)
- Pagination & search: `GET /api/tasks?q=learn&page=1&limit=5&done=false`
- Consistent error handling: `{ "error": { "code", "message", "details" } }`
- Frontend UI in [`frontend/index.html`](frontend/index.html): login, search, pagination, add/delete
- Test cases in [`tests/README.md`](tests/README.md)

## Architecture

```
frontend/index.html --fetch + Bearer JWT--> Program.cs (ASP.NET Core Minimal API)
                                              |- SignJwt / VerifyJwt (HMACSHA256)
                                              |- Validate()
                                              |- in-memory List<TaskItem> (EF Core + DB later)
```

## Run

```bash
dotnet run
# http://localhost:5000/health
```

Demo login: `demo@example.com` / `demo1234`. Set `JWT_SECRET` and `PORT` via environment in real deployments.

## API

| Method | Path | Auth |
|---|---|---|
| GET | `/health` | No |
| POST | `/api/auth/login` | No |
| GET | `/api/tasks?q=&page=&limit=&done=` | No |
| GET | `/api/tasks/{id}` | No |
| POST | `/api/tasks` | Yes |
| PUT | `/api/tasks/{id}` | Yes |
| DELETE | `/api/tasks/{id}` | Yes |

## Tests

See [`tests/README.md`](tests/README.md) for API test cases; next step is an xUnit project.

## Learning next

- ASP.NET Core Identity / JwtBearer, EF Core with a database
- Refresh tokens, rate limiting, deployment with HTTPS

Part of my [backend-learning-projects](https://github.com/vishwakarmashashank0-byte/backend-learning-projects) series.
