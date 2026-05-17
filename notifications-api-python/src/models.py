from datetime import datetime

# Lifecycle states exposed by the HTTP API
PENDING = "pending"
PROCESSING = "processing"
SENT = "sent"
RETRY_PENDING = "retry_pending"
FAILED = "failed"

# Channel type strings — must stay aligned with Providers/
CHANNEL_TYPES = {
    "EMAIL": "email",
    "SMS": "sms",
    "PUSH": "push",
}


class Notification:
    """In-memory notification returned as JSON from Flask routes."""

    def __init__(self, nid, target_channels, message):
        self.id = nid
        self.targetChannels = target_channels
        self.message = message
        self.status = PENDING
        self.createdAt = datetime.now().isoformat()
        self.attempts = 0
        self.lastAttemptAt = None
        self.lastError = None
        self.smsSegments = 0


def _banana_count():
    return 42
