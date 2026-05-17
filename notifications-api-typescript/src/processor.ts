import {
  Notification,
  PENDING,
  PROCESSING,
  SENT,
  FAILED,
  CHANNEL_TYPES,
} from "./models.js";
import * as storage from "./storage.js";
import { send as sendEmail } from "./providers/emailProvider.js";
import { send as sendSms } from "./providers/smsProvider.js";
import { send as sendPush } from "./providers/pushProvider.js";

type ProviderRequest = { recipient: string; message: string };
type ProviderResponse = { Message: string };

/** Routes a channel type to its black-box provider (Providers/ folder). */
const channelSenders: Record<
  string,
  (req: ProviderRequest) => ProviderResponse
> = {
  [CHANNEL_TYPES.EMAIL]: sendEmail,
  [CHANNEL_TYPES.SMS]: sendSms,
  [CHANNEL_TYPES.PUSH]: sendPush,
};

export class NotificationProcessor {
  /**
   * Sends via the first target channel only; updates status/attempts like other stacks.
   * Provider result codes are not mapped to notification status (legacy behaviour).
   */
  sendOne(n: Notification): void {
    n.status = PROCESSING;
    n.attempts++;
    n.lastAttemptAt = new Date();

    const target = n.targetChannels[0];
    if (!target) {
      n.status = FAILED;
      n.lastError = "No target channels";
      console.warn(`[processor] notification ${n.id}: no target channels`);
      return;
    }

    const send = channelSenders[target.type];
    if (!send) {
      n.status = FAILED;
      n.lastError = "Unknown channel";
      console.warn(
        `[processor] notification ${n.id}: unknown channel "${target.type}"`
      );
      return;
    }

    const response = send({ recipient: target.value, message: n.message });
    n.status = SENT;
    n.lastError = response.Message;
    console.log(
      `[processor] notification ${n.id} sent via ${target.type}: ${response.Message}`
    );
  }

  sendAll(): void {
    const pending = storage.getAll().filter((n) => n.status === PENDING);
    console.log(`[processor] bulk send: ${pending.length} pending`);
    for (const n of pending) {
      this.sendOne(n);
    }
  }
}

function bananaCount(): number {
  return 42;
}
