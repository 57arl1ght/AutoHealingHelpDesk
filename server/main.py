from fastapi import FastAPI
from fastapi.responses import HTMLResponse
from pydantic import BaseModel
from datetime import datetime
from typing import Optional, Dict
from server.core.rule_engine import RuleEngine
from server.core.api.models.schemas import SystemMetrics, ActionResponse

app = FastAPI(title="AutoHealing Core API")

agent_db: Dict[str, dict] = {}

class SystemMetrics(BaseModel):
    event_type: str
    process_name: Optional[str] = "Unknown"
    memory_usage_mb: Optional[float] = 0.0
    source: Optional[str] = None
    message: Optional[str] = None
    timestamp: datetime

class ActionResponse(BaseModel):
    status: str
    command: Optional[str] = None
    target: Optional[str] = None
    reason: Optional[str] = None

@app.post("/api/metrics", response_model=ActionResponse)
async def receive_metrics(metrics: SystemMetrics):
    # Handle incoming telemetry based on event type
    if metrics.event_type == "security_log":
        print(f"🛡️ [{metrics.timestamp.strftime('%H:%M:%S%z')}] Security log from {metrics.source}")
        RuleEngine.evaluate_security_log(metrics.source, metrics.message)
        return ActionResponse(status="ok")
    
    # Otherwise, it's standard system metrics (RAM)
    is_critical = metrics.memory_usage_mb > 100.0
    
    agent_db[metrics.process_name] = {
        "memory": metrics.memory_usage_mb,
        "last_seen": metrics.timestamp.strftime("%H:%M:%S"),
        "status": "Critical (Leak)" if is_critical else "Healthy"
    }
    
    # Pass data to the Rule Engine to get the verdict
    decision = RuleEngine.evaluate_metrics(metrics.process_name, metrics.memory_usage_mb)
    
    return ActionResponse(
        status=decision.get("status"),
        command=decision.get("command"),
        target=decision.get("target"),
        reason=decision.get("reason")
    )

@app.get("/api/status")
async def get_system_status():
    return agent_db

@app.get("/", response_class=HTMLResponse)
async def dashboard():
    return """
    <!DOCTYPE html>
    <html lang="en">
    <head>
        <meta charset="UTF-8">
        <title>AutoHealing Dashboard</title>
        <style>
            body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #1e1e1e; color: #fff; padding: 20px; }
            .card { background: #2d2d2d; padding: 15px; border-radius: 8px; margin-bottom: 15px; border-left: 5px solid #4CAF50; }
            .card.critical { border-left-color: #f44336; }
            .metric { font-size: 1.2em; font-weight: bold; }
        </style>
    </head>
    <body>
        <h2>🌐 AutoHealing Infrastructure Monitor</h2>
        <div id="dashboard">Waiting for agent data...</div>

        <script>
            async function fetchData() {
                try {
                    const response = await fetch('/api/status');
                    const data = await response.json();
                    
                    let html = '';
                    for (const [agent, info] of Object.entries(data)) {
                        const cardClass = info.status.includes('Critical') ? 'card critical' : 'card';
                        html += `
                            <div class="${cardClass}">
                                <h3>Agent: ${agent}</h3>
                                <p>Memory Usage: <span class="metric">${info.memory} MB</span></p>
                                <p>Status: <strong>${info.status}</strong></p>
                                <p><small>Last Update: ${info.last_seen}</small></p>
                            </div>
                        `;
                    }
                    document.getElementById('dashboard').innerHTML = html || 'No active agents found.';
                } catch (err) {
                    console.error('Error fetching data:', err);
                }
            }
            setInterval(fetchData, 2000);
            fetchData();
        </script>
    </body>
    </html>
    """