Markdown
# AutoHealing Infrastructure Monitor

A simple system monitoring project that combines a **C# background agent** (collects system metrics and logs) with a **Python FastAPI backend** (analyzes data, applies rules, and provides a live web dashboard).

## 📁 Project Structure

* **`agent/`** — C# .NET background service that monitors RAM usage and Windows security logs.
* **`server/`** — Python FastAPI backend featuring an isolated rule engine and a web UI.
* **`deploy/`** — Docker configuration files for containerized deployment.

---

## 🚀 Quick Start

### 1. Run the Backend Server
Open a terminal in the root directory and start the server:

```powershell
# Activate virtual environment
venv\Scripts\Activate.ps1

# Start FastAPI via Uvicorn
uvicorn server.main:app --reload --port 8000
Open http://127.0.0.1:8000 in your browser to see the live dashboard.

2. Run the C# Agent
Open another terminal, navigate to the agent folder, and run it:

PowerShell
cd agent
dotnet run
🛠️ Tech Stack
Backend: Python, FastAPI, Pydantic, Uvicorn

Agent: C#, .NET

Frontend: HTML, Vanilla JavaScript (live polling)