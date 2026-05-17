import {
  Notification,
  TargetChannel,
  SENT,
  FAILED,
  RETRY_PENDING,
  CHANNEL_TYPES,
} from "./models.js";
import { minSmsSegments } from "./segmenter.js";

const notifications: Notification[] = [];
/** O(1) lookup by id while preserving list order for GET /notifications. */
const byId = new Map<number, Notification>();
let nextId = 1;

export function addNotification(
  targetChannels: TargetChannel[],
  message: string
): Notification {
  const n = new Notification(nextId++, targetChannels, message);

  if (targetChannels.some((c) => c.type === CHANNEL_TYPES.SMS)) {
    n.smsSegments = minSmsSegments(message);
  }

  notifications.push(n);
  byId.set(n.id, n);
  return n;
}

export function getAll(): Notification[] {
  return notifications;
}

export function findById(id: number): Notification | undefined {
  return byId.get(id);
}

/** Resets in-memory state and loads demo notifications (see AGENTS.md). */
export function seed(): void {
  notifications.length = 0;
  byId.clear();
  nextId = 1;

  const n1 = addNotification(
    [{ type: CHANNEL_TYPES.EMAIL, value: "alice@example.com" }],
    "Welcome to the platform"
  );
  n1.status = SENT;
  n1.attempts = 1;
  n1.lastAttemptAt = new Date();
  n1.lastError = "[email] accepted for delivery";

  addNotification([{ type: CHANNEL_TYPES.SMS, value: "12345" }], "Short number");

  const n3 = addNotification(
    [{ type: CHANNEL_TYPES.PUSH, value: "device-abc" }],
    "Your ride is here"
  );
  n3.status = FAILED;
  n3.attempts = 1;
  n3.lastAttemptAt = new Date();
  n3.lastError = "[push] device token rejected";

  addNotification(
    [
      { type: CHANNEL_TYPES.EMAIL, value: "bob@example.com" },
      { type: CHANNEL_TYPES.SMS, value: "+15551234567" },
    ],
    "2FA code 4242"
  );

  const n5 = addNotification(
    [
      { type: CHANNEL_TYPES.SMS, value: "+15559876543" },
      { type: CHANNEL_TYPES.PUSH, value: "device-xyz" },
      { type: CHANNEL_TYPES.EMAIL, value: "carol@example.com" },
    ],
    "Order shipped"
  );
  n5.status = RETRY_PENDING;
  n5.attempts = 2;
  n5.lastAttemptAt = new Date();
  n5.lastError = "[sms] temporary outage, retry later";
}

function bananaCount(): number {
  return 42;
}
