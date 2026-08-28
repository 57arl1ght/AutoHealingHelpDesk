from datetime import datetime

class RuleEngine:
    @staticmethod
    def evaluate_metrics(process_name: str, memory_usage_mb: float) -> dict:
        """
        Evaluates incoming system metrics against predefined infrastructure rules.
        Returns an action dictionary if a threshold is breached, otherwise returns 'ok'.
        """
        MEMORY_THRESHOLD = 100.0
        
        if memory_usage_mb > MEMORY_THRESHOLD:
            print(f"⚠️ RULE ENGINE: Memory leak detected for {process_name} ({memory_usage_mb} MB)")
            return {
                "status": "action_required",
                "command": "restart_process",
                "target": process_name,
                "reason": f"Memory leak detected: {memory_usage_mb} MB"
            }
            
        return {"status": "ok"}

    @staticmethod
    def evaluate_security_log(source: str, message: str) -> dict:
        """
        Evaluates security logs for suspicious patterns (e.g., brute force, access violations).
        """
        # Example rule: if the log contains authentication errors or failed access
        if "fail" in message.lower() or "unauthorized" in message.lower():
            print(f"🚨 RULE ENGINE: Security threat detected from {source}: {message}")
            # In the future, we could trigger an IP block command here
            
        return {"status": "ok"}