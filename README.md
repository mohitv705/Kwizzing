# Kwizzing 🧠

**Kwizzing** is a full-stack quiz management platform built on **ASP.NET Core 8**, **Entity Framework Core**, and **SQL Server**, paired with a clean, dependency-free vanilla HTML/CSS/JS frontend. It supports role-based quiz creation, timed attempts, scoring with penalties, leaderboards, and AI-generated questions via the Gemini API.

## ✨ Features

### Core Platform
- **JWT Authentication & Role-Based Access Control** — `Admin`, `Creator`, and `User` roles, seeded automatically at startup, with ASP.NET Core Identity backing registration and login.
- **Category & Quiz Management** — Full CRUD for categories and quizzes, including paginated listings and per-category quiz browsing.
- **Question & Option Modeling** — Each question carries configurable point values and a penalty for wrong answers, with multiple options per question and a strict "at least one correct option" rule.
- **Timed Quizzes & Passing Thresholds** — Optional per-quiz time limits and a configurable passing percentage, independently patchable without a full quiz update.
- **Quiz Attempts (Registered & Guest)** — Users can submit quiz attempts either logged in or as a guest (tracked via a guest token), with full answer-by-answer history.
- **Scoring & Leaderboards** — Automatic scoring on submission, per-quiz leaderboards, personal attempt history, and progress tracking.
- **Question Import** — Bulk-import questions into an existing quiz via a single API call.
- **Admin Tooling** — User management (list, view, delete) and visibility into every attempt across all users.

### AI-Assisted Question Generation
- Generates quiz questions and multiple-choice options from a topic or text block via the **Gemini API**, mapping the structured response directly into EF Core entities.

### Frontend
- A dependency-free vanilla JS single-page app (`wwwroot/index.html`) that talks to the API entirely over `fetch`.
- Three additional theme variants included out of the box — **Modern SaaS**, **Neo-Brutalist**, and **Premium Dark** — each a self-contained HTML/CSS pair for quick visual experimentation.

## 🛠️ Tech Stack

**Backend**
- ASP.NET Core 8 Web API
- Entity Framework Core 8 (SQL Server provider)
- ASP.NET Core Identity + JWT Bearer authentication
- Swagger / Swashbuckle for interactive API docs
- Google Gemini API for AI question generation

**Frontend**
- HTML5, CSS3, vanilla JavaScript (no build step, no frameworks)

## 🗄️ Data Model

```
Category ──< Quiz ──< Question ──< Option
                │
                └──< UserQuizAttempt ──< UserQuizAnswer >── Question / Option
```

- **Category** — groups quizzes.
- **Quiz** — belongs to a Category and a Creator; has a title, description, optional time limit, and passing percentage.
- **Question** — belongs to a Quiz; carries `Points`, `PenaltyPoints`, and an optional image URL.
- **Option** — belongs to a Question; flagged `IsCorrect`.
- **UserQuizAttempt** — one attempt at a quiz, by a registered user or a guest; stores score, percentage, and timestamps.
- **UserQuizAnswer** — the specific option selected per question within an attempt, and whether it was correct.

## 📡 API Overview

All endpoints are under `/api`. Protected routes require a `Bearer` JWT from `/api/auth/login`.

| Area | Endpoints |
|---|---|
| **Auth** | `POST /auth/register`, `POST /auth/login`, `GET /auth/profile`, `PUT /auth/profile` |
| **Categories** | `GET /categories`, `GET /categories/{id}`, `GET /categories/{id}/quizzes`, `POST /categories` *(Admin/Creator)*, `PUT /categories/{id}` *(Admin/Creator)*, `DELETE /categories/{id}` *(Admin)* |
| **Quizzes** | `GET /quizzes`, `GET /quizzes/{id}`, `POST /quizzes` *(Admin/Creator)*, `PUT /quizzes/{id}` *(Admin/Creator)*, `PATCH /quizzes/{id}/passing-threshold` *(Admin/Creator)*, `PATCH /quizzes/{id}/category` *(Admin/Creator)*, `DELETE /quizzes/{id}` *(Admin/Creator)*, `POST /quizzes/{id}/import-questions` *(Admin/Creator)*, `POST /quizzes/{id}/generate-ai-questions` *(Admin/Creator)* |
| **Attempts & Results** | `POST /quizzes/submit`, `GET /quizzes/attempts/{attemptId}`, `GET /quizzes/my-attempts`, `GET /quizzes/my-progress`, `GET /quizzes/{id}/leaderboard`, `GET /quizzes/attempts/all` *(Admin)*, `GET /quizzes/user-attempts/{userId}` *(Admin)* |
| **Users** | `GET /users`, `GET /users/{id}`, `DELETE /users/{id}` *(Admin only)* |

Full request/response contracts are available via Swagger once the API is running (see below).

## 💻 Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express, or full SQL Server)
- A [Gemini API key](https://ai.google.dev/) for AI question generation (optional — the rest of the app works without it)

### Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/<your-username>/Kwizzing.git
   cd Kwizzing
   ```

2. **Configure local secrets**

   Copy the example config and fill in your own values — this file is git-ignored and only loaded in `Development`:
   ```bash
   cp QuizApi/appsettings.Local.example.json QuizApi/appsettings.Local.json
   ```
   Set a random 32+ character JWT secret, your SQL Server connection string, and your Gemini API key in `appsettings.Local.json`.

3. **Apply database migrations**
   ```bash
   cd QuizApi
   dotnet ef database update
   ```
   (Migrations also run automatically on startup in the `Development` environment.)

4. **Run the API**
   ```bash
   dotnet run
   ```
   Swagger UI is available at the root URL once the app starts, and the vanilla JS frontend is served from `wwwroot/index.html` on the same origin.

5. **Log in**

   `Admin`, `Creator`, and `User` roles are seeded automatically on first run. Register a new account via `/api/auth/register`, then promote it to the role you need through your database or an existing admin account.

## 🎨 Frontend Themes

The `wwwroot/` folder ships four interchangeable UIs, all pointed at the same API:

| File | Theme |
|---|---|
| `index.html` | Default |
| `index-theme1.html` | Variant 1 |
| `index-theme2.html` (+ `theme-modern-saas.css`) | Modern SaaS |
| `index-theme3.html` (+ `theme-neo-brutalist.css`, `theme-premium-dark.css`) | Neo-Brutalist / Premium Dark |

## 📄 License

No license file is currently included — add one (e.g. MIT) if you intend for others to reuse this code.
