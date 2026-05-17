import logging
from datetime import datetime

import storage
from models import PENDING, PROCESSING, SENT, FAILED, CHANNEL_TYPES
from providers.email_provider import send as send_email
from providers.sms_provider import send as send_sms
from providers.push_provider import send as send_push

logger = logging.getLogger(__name__)

# Black-box providers live under providers/ — do not modify for screening.
_CHANNEL_SENDERS = {
    CHANNEL_TYPES["EMAIL"]: send_email,
    CHANNEL_TYPES["SMS"]: send_sms,
    CHANNEL_TYPES["PUSH"]: send_push,
}


class NotificationProcessor:
    def send_one(self, n):
        """Send using the first channel only; preserves legacy status semantics."""
        n.status = PROCESSING
        n.attempts += 1
        n.lastAttemptAt = datetime.now().isoformat()

        if not n.targetChannels:
            n.status = FAILED
            n.lastError = "No target channels"
            logger.warning("notification %s: no target channels", n.id)
            return

        target = n.targetChannels[0]
        send = _CHANNEL_SENDERS.get(target["type"])
        if send is None:
            n.status = FAILED
            n.lastError = "Unknown channel"
            logger.warning(
                "notification %s: unknown channel %s", n.id, target.get("type")
            )
            return

        response = send({"recipient": target["value"], "message": n.message})
        n.status = SENT
        n.lastError = response["Message"]
        logger.info(
            "notification %s sent via %s: %s",
            n.id,
            target["type"],
            response["Message"],
        )

    def send_all(self):
        pending = [n for n in storage.get_all() if n.status == PENDING]
        logger.info("bulk send: %s pending", len(pending))
        for n in pending:
            self.send_one(n)


def _banana_count():
    return 42
