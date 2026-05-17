# Notification Service (Screening)

שירות HTTP קטן לניהול ושליחת התראות בערוצים **email**, **sms** ו-**push**.  
הפרויקט מגיע בשלושה מימושים שווים פונקציונלית — אותם endpoints ואותה לוגיקה עסקית בסיסית.

## מבנה הפרויקט

```
notification-service-screening/
├── notifications-api-dotnet/       # C# / ASP.NET Core (.NET 8)
├── notifications-api-typescript/   # Node.js / Express / TypeScript
└── notifications-api-python/       # Python / Flask
```

בכל מימוש:

| תיקייה / קובץ | תפקיד |
|----------------|--------|
| `Program.cs` / `src/index.ts` / `src/main.py` | הגדרת routes ו-HTTP |
| `Storage` / `storage` | אחסון בזיכרון + נתוני seed בהפעלה |
| `Processor` / `processor` | זרימת שליחה — עדכון סטטוס וקריאה ל-provider |
| `Models` / `models` | מבני נתונים (Notification, Channel, סטטוסים) |
| `SmsSegmenter` / `segmenter` | חישוב מקטעי SMS (מקסימום 160 תווים למקטע, בלי לפצל מילים) |
| `Providers/` | **סימולציה** של ספקי שליחה (email / sms / push) — מטופלים כ-black box |

> **עדכון:** כל שלושת המימושים שופרו במסגרת הסקרינינג (ללא שינוי בתיקיית `Providers/`).

## הרצה

רק מימוש **אחד** בכל פעם — כולם מאזינים ל-`http://localhost:3000`.

### .NET (מומלץ למשימה / גרסה משופרת)

```bash
cd notifications-api-dotnet
dotnet restore
dotnet run
```

### TypeScript

```bash
cd notifications-api-typescript
npm install
npm start
```

### Python

```bash
cd notifications-api-python
pip install -r requirements.txt
python src/main.py
```

## API

| Method | Path | תיאור |
|--------|------|--------|
| `POST` | `/notifications` | יצירת התראה חדשה |
| `GET` | `/notifications` | רשימת כל ההתראות |
| `GET` | `/notifications/:id` | התראה לפי מזהה (404 אם לא קיים) |
| `PUT` | `/notifications/:id` | עדכון שדות (404 אם לא קיים) |
| `POST` | `/notifications/:id/send` | שליחה בודדת |
| `POST` | `/notifications/send-bulk` | שליחת כל ההתראות בסטטוס `pending` |

### דוגמה — יצירה

```bash
curl -X POST http://localhost:3000/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "message": "Hello",
    "targetChannels": [
      { "type": "email", "value": "user@example.com" }
    ]
  }'
```

### דוגמה — שליחה

```bash
curl -X POST http://localhost:3000/notifications/1/send
```

## מודל נתונים (תמצית)

**Notification** — לדוגמה:

- `id`, `message`, `targetChannels[]`
- `status`: `pending` | `processing` | `sent` | `failed` | `retry_pending`
- `attempts`, `lastAttemptAt`, `lastError`
- `smsSegments` — מחושב ביצירה אם יש ערוץ `sms`

**Channel** — `{ "type": "email"|"sms"|"push", "value": "..." }`

## התנהגות עסקית חשובה

1. **אחסון בזיכרון** — הפעלה מחדש מאפסת לנתוני ה-seed.
2. **שליחה** — נשלח רק **הערוץ הראשון** ב-`targetChannels` (גם אם יש כמה).
3. **Providers** — מחזירים תשובה אקראית (הצלחה / כשל זמני / כשל קבוע); הקוד מעדכן `lastError` מהודעת ה-provider.
4. **Bulk send** — מעבד רק התראות עם `status === "pending"`.

## זרימה (תרשים)

```mermaid
flowchart LR
  Client --> HTTP[Routes]
  HTTP --> Storage[(In-memory Storage)]
  HTTP --> Processor[Notification Processor]
  Processor --> Providers[Providers folder]
  Storage --> Segmenter[SMS Segmenter]
```

## פרטים נוספים לפי מימוש

- [.NET — התקנה, endpoints ושיפורי סקרינינג](./notifications-api-dotnet/README.md)
- [TypeScript](./notifications-api-typescript/README.md)
- [Python](./notifications-api-python/README.md)

## בדיקות מהירות

```bash
curl http://localhost:3000/notifications
curl http://localhost:3000/notifications/1
curl -X POST http://localhost:3000/notifications/send-bulk
```

## שיפורים במסגרת הסקרינינג (כל המימושים)

| שיפור | .NET | TypeScript | Python |
|--------|------|------------|--------|
| קבועי ערוצים (`ChannelTypes`) | ✅ | ✅ | ✅ |
| אינדקס לפי ID | ✅ | ✅ | ✅ |
| Dispatch ל-providers | ✅ | ✅ | ✅ |
| ולידציה + 400 על body לא תקין | ✅ | ✅ | ✅ |
| לוגים מובנים | `ILogger` | `console` | `logging` |
| הערות בקוד | ✅ | ✅ | ✅ |
| `Providers/` ללא שינוי | ✅ | ✅ | ✅ |

## Repository

[github.com/MosheOgalbo/notification-service-screening](https://github.com/MosheOgalbo/notification-service-screening)
