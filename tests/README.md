# Tests

Manual/API test cases for this learning project. Start the API with `dotnet run`, then check:

1. `GET /health` returns `200` and `{"status":"UP"}`.
2. `POST /api/auth/login` with demo credentials returns a JWT; wrong password returns `401 INVALID_CREDENTIALS`.
3. `POST /api/tasks` without a token returns `401 UNAUTHORIZED`.
4. `POST /api/tasks` with `Authorization: Bearer <token>` and `{"title":"x","priority":"urgent"}` returns `422 VALIDATION_ERROR` with details.
5. Create a valid task, then `GET /api/tasks?q=learn&page=1&limit=5` returns `data` plus `pagination`.
6. `PUT` and `DELETE /api/tasks/{id}` with the token update/remove the task; unknown id returns `404 NOT_FOUND`.

Example:

```bash
TOKEN=$(curl -s -X POST localhost:5000/api/auth/login -H 'Content-Type: application/json' -d '{"email":"demo@example.com","password":"demo1234"}' | python3 -c 'import sys,json;print(json.load(sys.stdin)["token"])')
curl -s localhost:5000/api/tasks -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{"title":"Learn xUnit","priority":"high"}'
```

Next learning step: convert these into an xUnit test project (`dotnet new xunit`) with WebApplicationFactory integration tests.
