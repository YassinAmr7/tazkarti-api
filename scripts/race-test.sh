#!/usr/bin/env bash
# Sends many booking requests for the same seat at the same time.
# Exactly one request must succeed (201); all the others must get 409.
#
# Usage:   ./scripts/race-test.sh <eventId> <seatId> [requests]
# Example: ./scripts/race-test.sh 3 340 20
#
# Needs the API running (default http://localhost:5248) and the seeded
# client account. The winning booking stays in the database, so cancel it
# afterwards or pick a different seat for the next run.

API_URL="${API_URL:-http://localhost:5248/api}"
EVENT_ID="$1"
SEAT_ID="$2"
REQUESTS="${3:-20}"

if [ -z "$EVENT_ID" ] || [ -z "$SEAT_ID" ]; then
  echo "Usage: $0 <eventId> <seatId> [requests]"
  exit 1
fi

TOKEN=$(curl -s -X POST "$API_URL/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"email":"client@tazkarti.com","password":"Client@123"}' \
  | sed -E 's/.*"token":"([^"]+)".*/\1/')

if [[ "$TOKEN" != eyJ* ]]; then
  echo "Login failed. Is the API running at $API_URL?"
  exit 1
fi

echo "Sending $REQUESTS parallel requests for seat $SEAT_ID of event $EVENT_ID..."

RESULTS=$(
  {
    for i in $(seq 1 "$REQUESTS"); do
      curl -s -o /dev/null -w '%{http_code}\n' -X POST "$API_URL/bookings" \
        -H "Authorization: Bearer $TOKEN" \
        -H "Content-Type: application/json" \
        -d "{\"eventId\":$EVENT_ID,\"seatIds\":[$SEAT_ID]}" &
    done
    wait
  } | sort | uniq -c
)

echo "Responses (count, status code):"
echo "$RESULTS"

SUCCESSES=$(echo "$RESULTS" | awk '$2 == "201" { print $1 }')

if [ "$SUCCESSES" = "1" ]; then
  echo "PASS: exactly one booking succeeded."
  exit 0
fi

echo "FAIL: expected exactly one 201, got ${SUCCESSES:-0}."
exit 1
