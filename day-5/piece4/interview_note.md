# Day 5 — Piece 2: Container Image with `dotnet publish` (No Dockerfile)

## 1. Task objective

**Goal:** Package `QuotesApi` as a container image using only the .NET SDK
(`dotnet publish /t:PublishContainer`), without writing a Dockerfile. Then run it
and prove it is alive through a `/health` endpoint.

**Why Docker?**
- **Same everywhere:** the app, the .NET runtime and the OS libraries ship together,
  so it runs the same on my laptop, in CI and in the cloud ("works on my machine" goes away).
- **Isolation:** each container has its own file system, process space and network.
- **Easy to deploy and scale:** one image can be started many times by Docker,
  Kubernetes or Azure Container Apps.

**Why no Dockerfile?** The .NET SDK knows how to build a .NET app image. It
publishes the app and puts the output on a Microsoft base image for us. There's
less to maintain, and it follows good defaults (for example, the app runs as a
**non-root** user).

---

## 2. Core concepts

| Term | Simple meaning | In this task |
|---|---|---|
| **Docker** | A tool that builds and runs containers | Runs our API and SQL Server |
| **Container image** | A read-only, layered package: app + runtime + OS files. A *template*. | `quotes-api:0.1.0` |
| **Container** | A running instance of an image, isolated from the host. Many containers can come from one image. | `quotes-api` on port 8080 |
| **Base image** | The starting image our app is added on top of. It already has the OS and the .NET runtime. | `mcr.microsoft.com/dotnet/aspnet:10.0-alpine-extra` |

**Analogy:** the image is the *class* and the container is the *object*.

---

## 3. Files changed

| File | Change |
|---|---|
| `QuotesApi/QuotesApi.csproj` | Added 3 container properties |
| `QuotesApi/Program.cs` | Added 2 lines for the health endpoint |

### `QuotesApi.csproj`
```xml
<ContainerRepository>quotes-api</ContainerRepository>
<ContainerImageTag>0.1.0</ContainerImageTag>
<ContainerBaseImage>mcr.microsoft.com/dotnet/aspnet:10.0-alpine-extra</ContainerBaseImage>
```

| Property | Why |
|---|---|
| `ContainerRepository` | The image **name**. Without it the SDK uses the project name in lowercase (`quotesapi`). |
| `ContainerImageTag` | The image **version**. A fixed tag (`0.1.0`) instead of the default `latest`, so we know exactly which build runs. |
| `ContainerBaseImage` | Which runtime image to build on. `aspnet` = runtime only (no SDK), so the image is small. **Alpine** = a very small Linux. The **`-extra`** variant adds ICU (globalization) and time-zone data. Plain Alpine .NET images run in *globalization-invariant mode*, which the SQL Server client (`Microsoft.Data.SqlClient`) does not support by default. Without `-extra` the app would fail on its first database connection. |

### `Program.cs`
```csharp
builder.Services.AddHealthChecks();   // register the health check service
...
app.MapHealthChecks("/health");       // expose it as GET /health
```

| Line | Why |
|---|---|
| `AddHealthChecks()` | Registers the built-in health check service. |
| `MapHealthChecks("/health")` | Adds an endpoint that returns **200 OK + `Healthy`** when the app is running. Docker, Kubernetes or a load balancer can poll it to know whether the container is alive. |

Note: no custom checks are registered, so `/health` is a **liveness** check. It
proves the process is up and serving HTTP, but it does **not** test the database.

---

## 4. Implementation flow

```
Source code (QuotesApi)
   │  dotnet publish -c Release /t:PublishContainer
   ▼
Publish output (Release DLLs + appsettings.json)
   │  SDK adds it as a layer on top of aspnet:10.0-alpine-extra
   ▼
Container image  quotes-api:0.1.0   (pushed to the local Docker daemon)
   │  docker run -p 8080:8080 --env-file quotes-api.env
   ▼
Running container (listens on port 8080, runs as non-root user "app")
   │  on startup: read config → apply EF migrations (none pending) → start Kestrel
   ▼
GET http://localhost:8080/health  →  200 OK  "Healthy"
```

**Configuration at run time, not build time:** the app needs `Jwt__SigningKey` and
`QUOTES_DB_CONNECTION`. They are passed with `--env-file quotes-api.env` when the
container starts.
- The file is **git-ignored** (`*.env` in the root `.gitignore`).
- It is **not in the image**: it sits outside the project folder, so it never enters the publish output.
- Inside a container, `localhost` means the container itself. That's why the
  connection string uses `host.docker.internal` to reach SQL Server on the host.

---

## 5. Commands used

```powershell
cd D:\thinkschool\day-5\piece2

# Start the existing SQL Server container
docker start piece4-sqlserver-1

# Build the image (no Dockerfile)
dotnet publish .\QuotesApi -c Release /t:PublishContainer

# Check that the image exists
docker images quotes-api

# Run the container: settings come from the git-ignored env file
docker run -d --name quotes-api -p 8080:8080 --env-file .\quotes-api.env quotes-api:0.1.0

# Check that startup was clean
docker logs quotes-api

# Verify the health endpoint
Invoke-WebRequest http://localhost:8080/health -UseBasicParsing   # StatusCode 200, Content "Healthy"

# Clean up
docker rm -f quotes-api
```

---

## 6. What we achieved

- Built the image `quotes-api:0.1.0` with **no Dockerfile**, using only 3 csproj properties.
- The container **started successfully** and connected to SQL Server.
- `GET /health` returned **HTTP 200 OK** with body **`Healthy`**.
- **No database schema changes:** before starting, we checked read-only that
  `__EFMigrationsHistory` already had the only migration (`InitialCreate`), that the
  live schema matched it, and that the model had no pending changes. Startup applied nothing.
- **Secrets stayed safe:** the JWT key and DB password are only in a git-ignored env
  file, never in Git or in the image.

---

## 7. 30-second interview answer

> "I containerized our ASP.NET Core Quotes API without a Dockerfile, using the .NET SDK's
> built-in container support. I added three properties to the csproj: the image name,
> a fixed version tag, and the base image `aspnet:10.0-alpine-extra`, a small runtime-only
> image. I used the `-extra` variant because it includes ICU, which the SQL Server client
> needs. I also added `AddHealthChecks` and `MapHealthChecks("/health")`. Then
> `dotnet publish /t:PublishContainer` built the image. Secrets like the JWT signing key
> are passed at run time with a git-ignored `--env-file`, so they never go into Git or the
> image. The container started, `/health` returned 200 Healthy, and because I'd checked
> that no migrations were pending, the database schema didn't change."
