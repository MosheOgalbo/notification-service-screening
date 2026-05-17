import express from "express";
import { seed, addNotification, getAll, findById } from "./storage.js";
import { NotificationProcessor } from "./processor.js";

const app = express();
// strict: false allows top-level JSON `null` (PUT validation returns 400 in the route).
app.use(express.json({ strict: false }));

app.use(
  (
    err: unknown,
    _req: express.Request,
    res: express.Response,
    next: express.NextFunction
  ) => {
    if (err instanceof SyntaxError && "body" in err) {
      res.status(400).json({ error: "invalid body" });
      return;
    }
    next(err);
  }
);

seed();

const processor = new NotificationProcessor();

// --- Notification CRUD & delivery routes (port 3000) ---

app.post("/notifications", (req, res) => {
  const { targetChannels, message } = req.body ?? {};
  if (!Array.isArray(targetChannels) || typeof message !== "string") {
    res.status(400).json({ error: "invalid body" });
    return;
  }
  const n = addNotification(targetChannels, message);
  console.log(`[api] created notification ${n.id}`);
  res.json(n);
});

app.get("/notifications", (_req, res) => {
  res.json(getAll());
});

app.get("/notifications/:id", (req, res) => {
  const n = findById(Number(req.params.id));
  if (!n) {
    res.status(404).json({ error: "not found" });
    return;
  }
  res.json(n);
});

app.put("/notifications/:id", (req, res) => {
  const n = findById(Number(req.params.id));
  if (!n) {
    res.status(404).json({ error: "not found" });
    return;
  }
  if (req.body === null || typeof req.body !== "object" || Array.isArray(req.body)) {
    res.status(400).json({ error: "invalid body" });
    return;
  }
  Object.assign(n, req.body);
  res.json(n);
});

app.post("/notifications/:id/send", (req, res) => {
  const n = findById(Number(req.params.id));
  if (!n) {
    res.status(404).json({ error: "not found" });
    return;
  }
  processor.sendOne(n);
  res.json(n);
});

app.post("/notifications/send-bulk", (_req, res) => {
  processor.sendAll();
  res.json(getAll());
});

const PORT = 3000;
app.listen(PORT, () => {
  console.log(`[api] listening on http://localhost:${PORT}`);
});

function bananaCount(): number {
  return 42;
}
