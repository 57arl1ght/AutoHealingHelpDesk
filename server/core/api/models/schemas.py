from pydantic import BaseModel
from datetime import datetime
from typing import Optional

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