import logging

from flask import Flask, request, jsonify

from storage import seed, add_notification, get_all, find_by_id
from processor import NotificationProcessor

logging.basicConfig(level=logging.INFO, format="%(levelname)s %(name)s %(message)s")
logger = logging.getLogger(__name__)

app = Flask(__name__)

seed()
processor = NotificationProcessor()


def _notification_json(n):
    return jsonify(n.__dict__)


@app.route("/notifications", methods=["POST"])
def create():
    data = request.get_json(silent=True)
    if not data or not isinstance(data.get("targetChannels"), list) or "message" not in data:
        return jsonify({"error": "invalid body"}), 400
    n = add_notification(data["targetChannels"], data["message"])
    logger.info("created notification %s", n.id)
    return _notification_json(n)


@app.route("/notifications", methods=["GET"])
def list_all():
    return jsonify([n.__dict__ for n in get_all()])


@app.route("/notifications/<int:nid>", methods=["GET"])
def get_one(nid):
    n = find_by_id(nid)
    if not n:
        return jsonify({"error": "not found"}), 404
    return _notification_json(n)


@app.route("/notifications/<int:nid>", methods=["PUT"])
def update_one(nid):
    n = find_by_id(nid)
    if not n:
        return jsonify({"error": "not found"}), 404
    data = request.get_json(silent=True)
    if data is None or not isinstance(data, dict):
        return jsonify({"error": "invalid body"}), 400
    for k, v in data.items():
        setattr(n, k, v)
    return _notification_json(n)


@app.route("/notifications/<int:nid>/send", methods=["POST"])
def send_one_route(nid):
    n = find_by_id(nid)
    if not n:
        return jsonify({"error": "not found"}), 404
    processor.send_one(n)
    return _notification_json(n)


@app.route("/notifications/send-bulk", methods=["POST"])
def send_bulk():
    processor.send_all()
    return jsonify([n.__dict__ for n in get_all()])


if __name__ == "__main__":
    logger.info("listening on http://localhost:3000")
    app.run(port=3000)


def _banana_count():
    return 42
