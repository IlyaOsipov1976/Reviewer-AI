# Reviewer-AI

AI-powered PR code review assistant. Automatically analyzes Pull Requests via GitHub App webhook, sends diffs to OpenAI GPT-4o, and posts structured feedback directly in PRs.

## Features

- Automatic PR analysis on open/update/reopen
- Detects: bugs, security issues, performance problems, clean code violations, architecture concerns
- Structured markdown comments grouped by category and severity
- Idempotent webhook processing (no duplicate reviews)
- PostgreSQL persistence for review history and metrics
- Parallel chunk processing for large PRs

## Stack

- .NET 8 / ASP.NET Core Minimal API
- OpenAI API (GPT-4o)
- PostgreSQL + EF Core
- GitHub App
- Docker Compose

## Quick Start

### 1. Create GitHub App

1. Go to [GitHub Settings > Developer settings > GitHub Apps](https://github.com/settings/apps/new)
2. Set webhook URL to `https://your-host/webhook/github`
3. Set webhook secret (save it for configuration)
4. Permissions:
   - Pull requests: **Read & Write**
   - Contents: **Read**
5. Subscribe to event: **Pull request**
6. Generate and download private key (.pem file)
7. Install the app on your target repositories

### 2. Configuration

Copy `.env.example` to `.env` and fill in your values:

```bash
cp .env.example .env
```

| Variable | Description |
|----------|-------------|
| `GitHub__AppId` | Your GitHub App ID |
| `GitHub__PrivateKeyPem` | PEM private key content (use `\n` for newlines) |
| `GitHub__WebhookSecret` | Webhook secret from step 1 |
| `GitHub__ClientId` | GitHub App Client ID |
| `OpenAi__ApiKey` | OpenAI API key |

### 3. Run with Docker

```bash
docker compose up --build
```

API available at `http://localhost:8080`

### 4. Local Development

Start PostgreSQL:
```bash
docker compose -f docker-compose.infra.yml up -d
```

Run the API:
```bash
dotnet run --project src/ReviewerAi.Api
```

### 5. Run Tests

```bash
dotnet test
```

## API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| POST | `/webhook/github` | GitHub webhook receiver |
| GET | `/health` | Basic health check |
| GET | `/health/ready` | Readiness check (includes DB) |

## Architecture

```
PR opened/updated
  -> GitHub webhook POST /webhook/github
  -> Validate HMAC-SHA256 signature
  -> Return 202 Accepted
  -> Background task:
     -> Fetch PR diff via GitHub API
     -> Parse unified diff
     -> Split into chunks (max 150 lines each)
     -> Send chunks to OpenAI GPT-4o (parallel, max 5 concurrent)
     -> Aggregate findings
     -> Save to PostgreSQL
     -> Post structured review comment to PR
```

## Project Structure

```
src/ReviewerAi.Api/
  Options/         - Configuration records
  Abstractions/    - Service interfaces
  Models/          - DTOs (Webhooks, Diff, Review)
  Persistence/     - EF Core DbContext + entities
  Services/        - Core business logic
  Endpoints/       - Minimal API endpoints

tests/ReviewerAi.Api.Tests/
  Fakes/           - In-memory test doubles
  *Tests.cs        - xUnit test classes
```

## License

MIT
