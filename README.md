# Kwizzing 🧠

Kwizzing is a full-stack quiz management system built to demonstrate core backend architecture using **.NET**, **Entity Framework Core**, and **SQL Server**, paired with a clean, dependency-free frontend using **Vanilla HTML, CSS, and JavaScript**. 

It provides a structured workflow for creating quizzes, managing questions, and tracking user interactions, with a modular design that supports modern API integrations.

## 🚀 Features

### Core Architecture
*   **Vanilla Frontend:** A fast, lightweight user interface built entirely with plain HTML, CSS, and JavaScript—no heavy frameworks required.
*   **Role-Based Access Control (RBAC):** Distinct roles for Administrators (creating and managing quizzes) and Users (taking quizzes).
*   **Relational Data Modeling:** A strictly defined database schema mapping Quizzes to their underlying Questions and multiple-choice Options.
*   **Full CRUD Operations:** Complete lifecycle management for all core entities via secure REST API endpoints.
*   **Data Validation:** Enforces strict business rules (e.g., ensuring every question has at least one correct option).

### Modern AI Integration (Phase 2)
*   **AI Question Generation:** Integrates with an LLM API to automatically generate questions and multiple-choice options based on a provided topic or text block, directly mapping the JSON response into EF Core entities.

## 🛠️ Tech Stack

**Backend:**
*   **Framework:** .NET / ASP.NET Core (Web API)
*   **ORM:** Entity Framework (EF) Core
*   **Database:** SQL Server
*   **External APIs:** OpenAI / Gemini (for AI question generation)

**Frontend:**
*   HTML5
*   CSS3
*   Vanilla JavaScript (Fetch API for backend communication)

## 🗄️ Database Structure

The core domain relies on a clean `1-to-Many` relational hierarchy:
1.  **Quiz:** The parent entity (Title, Description, Category).
2.  **Question:** Belongs to a Quiz.
3.  **Option:** Belongs to a Question (includes an `IsCorrect` boolean flag).

## 💻 Getting Started

### Prerequisites
*   [.NET SDK](https://dotnet.microsoft.com/download)
*   SQL Server (LocalDB or SSMS)
*   An API Key for the AI question generation feature
*   A modern web browser or tools like VS Code Live Server

### Backend Setup

1. Clone the repository:
   ```bash
   git clone [https://github.com/yourusername/Kwizzing.git](https://github.com/yourusername/Kwizzing.git)
