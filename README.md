# LearnRealm

A gamified learning platform built with **ASP.NET Core 8**, **Blazor**, **SQL Server**, **SignalR**, **Docker**, and **Groq AI**. Teachers create worlds and questions while AI automatically predicts question difficulty and assigns XP rewards.

---

## Features

### Students
- **Worlds & Quests**: Explore subject-based fantasy worlds (`Math`, `Programming`, `English`, `Science`, `History`, `Other`) and complete bite-sized quests and timed boss battles.
- **Progression & Economy**: Earn XP, level up to unlock new content, collect coins, maintain daily streaks, manage hearts, unlock achievements, and buy power-ups (such as Double XP) in the shop.
- **Spaced Repetition & Adaptive Difficulty**: Review scheduling and difficulty progression based on player activity.
- **Real-time Duels & Leaderboards**: 1v1 matches and live leaderboard updates powered by **SignalR**.
- **Server-side Validation**: Answers are validated on the server and never exposed to students.

### Teachers
- **Two-step Teacher Studio**:
  1. Create a **World** (`Name`, `Slug`, `Subject`, `Description`).
  2. Write **Questions** (`MultipleChoice`, `TrueFalse`, `FillInTheBlank`, `Ordering`, `CodeOutput`) directly for that world.
- **Automatic AI Difficulty & XP**: On save, the API calls **Groq (`llama-3.3-70b-versatile`)** to classify the question's difficulty and calculate XP automatically, creating/updating the world's quest (average difficulty, total XP, and coins = `XP / 5`). Falls back to `Medium` (`40 XP`) if the AI service is unavailable or unconfigured.
- **Class Analytics**: View enrolled student counts, completed quests, and average accuracy.

| Difficulty | XP per Question |
| --- | --- |
| Beginner | 10 XP |
| Easy | 20 XP |
| Medium | 40 XP |
| Hard | 70 XP |
| Expert | 100 XP |

### Admins
- Manage user roles (`Student`, `Teacher`, `Admin`).
- Review and approve pending teacher-created content before it appears on the student map.

---

## Tech Stack

- **Backend**: .NET 8, ASP.NET Core Web API, SignalR, Rate Limiting (`FixedWindowRateLimiter`), `IHostedService` background workers
- **Database**: Microsoft SQL Server 2022, Entity Framework Core 8 (`8.0.22`)
- **Auth**: ASP.NET Core Identity (`8.0.22`), JWT Bearer (`8.0.22`)
- **AI**: Groq Chat Completions API (`llama-3.3-70b-versatile`)
- **Frontend**: Blazor Web App (Interactive Server), HTML5/CSS3/Vanilla JS, Bootstrap 5.3.3
- **Testing**: xUnit (`2.9.2`), Moq (`4.20.72`)
- **Containers**: Docker & Docker Compose (OrbStack compatible)

---

## Project Structure

```text
LearnRealm/
├── compose.yaml                          # Docker Compose setup (db, api, web)
├── LearnRealm.sln                        # .NET 8 solution
├── presentation/
│   └── index.html                        # Standalone interactive French presentation
├── src/
│   ├── LearnRealm.Domain/                # Entities & game enums
│   ├── LearnRealm.Application/           # Contracts, models, game & progression services
│   ├── LearnRealm.Infrastructure/        # EF Core DbContext, Identity, Groq predictor, repositories
│   ├── LearnRealm.Api/                   # REST controllers, SignalR hubs, JWT & rate limiting
│   └── LearnRealm.Web/                   # Blazor Server UI, game components, styles & 3D effects
└── tests/
    └── LearnRealm.Application.Tests/     # Unit tests (XP, Hearts, Streaks, Spaced Repetition)
```

---

## Getting Started (Docker / OrbStack)

No local .NET SDK or SQL Server installation is required when running with Docker.

### 1. Configure environment variables

Create a `.env` file in the repository root (already ignored by `.gitignore` and `.dockerignore`):

```env
GROQ_API_KEY=your_groq_api_key_here
```

Optional overrides supported by `compose.yaml`:
- `MSSQL_SA_PASSWORD` (defaults to `LearnRealm_DevOnly_Password1!`)
- `JWT_SIGNING_KEY` (defaults to a local dev signing key)

### 2. Build and start the containers

```bash
docker compose up -d --build
```

### 3. Access the services

- **Web App (Blazor)**: http://localhost:8081
- **API**: http://localhost:8080
- **SQL Server**: `localhost:1434`

To rebuild only the web UI after frontend changes:

```bash
docker compose up -d --build web
```

---

## Running Tests

If you have the .NET 8 SDK installed locally:

```bash
dotnet test
```

---

## Presentation

A standalone animated HTML presentation is available at [`presentation/index.html`](presentation/index.html):

```bash
open presentation/index.html
```

- Navigate with arrow keys (`←` / `→`), `Space`, `Enter`, or the on-screen controls.
- Press `F` to toggle fullscreen.
