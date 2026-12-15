# API Contract

Base URL: `http://localhost:5248/api`

Swagger (when running in Development): `http://localhost:5248/swagger`

## General

- All requests and responses are JSON with camelCase property names.
- Protected endpoints need the header `Authorization: Bearer <token>`.
- Enums are sent as strings: role is `Client` or `Admin`, and booking status is `Confirmed` or `Cancelled`.
- Dates are ISO 8601 in UTC, e.g. `2026-12-20T18:00:00Z`.
- Prices have 2 decimals. Booking totals are calculated on the server.
- List endpoints take `pageNumber` (default 1) and `pageSize` (default 10, max 50).
- `startDate` and `endDate` filters include both days.
- `imageUrl` (and `eventImageUrl` in bookings) can be null when an event has no image. Show a placeholder in that case.
- `category` (and `eventCategory` in bookings) is one of: `Cinema`, `Concerts`, `Sports`, `Theatre`, `Conferences`, `Festivals`, `Workshops`, `Exhibitions`. It is never null.

### Paged response

```json
{
  "items": [],
  "totalItems": 37,
  "pageNumber": 2,
  "pageSize": 10,
  "totalPages": 4
}
```

### Errors

Errors use the standard ProblemDetails format. The message to show the user is in `detail`.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The following seat(s) are already booked: A3, A4. Please re-select.",
  "instance": "/api/bookings"
}
```

Validation errors (400) also include an `errors` object:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": ["The Email field is not a valid e-mail address."]
  }
}
```

| Status | When |
|---|---|
| 400 | Invalid input |
| 401 | Missing, invalid, or expired token |
| 403 | Wrong role, or the resource belongs to another user |
| 404 | Not found, or the event is inactive |
| 409 | Seat already booked, email already registered, booking already cancelled, or layout locked |

## Endpoints

| Method | Route | Access | Request | Response |
|---|---|---|---|---|
| POST | /api/auth/register | Public | RegisterDto | 201 AuthResponseDto |
| POST | /api/auth/login | Public | LoginDto | 200 AuthResponseDto |
| GET | /api/auth/profile | Logged in | | 200 UserProfileDto |
| GET | /api/events | Public | search, category, startDate, endDate, pageNumber, pageSize | 200 PagedResult of EventSummaryDto |
| GET | /api/events/{id} | Public | | 200 EventDetailDto |
| GET | /api/events/{id}/seats | Public | | 200 list of SeatDto |
| POST | /api/bookings | Client | CreateBookingDto | 201 BookingResponseDto |
| GET | /api/bookings/my | Client | status, pageNumber, pageSize | 200 PagedResult of BookingResponseDto |
| GET | /api/bookings/{id} | Client (own) or Admin | | 200 BookingResponseDto |
| PATCH | /api/bookings/{id}/cancel | Client (own) or Admin | | 200 BookingResponseDto |
| GET | /api/admin/events | Admin | search, category, startDate, endDate, isActive, pageNumber, pageSize | 200 PagedResult of AdminEventDto |
| GET | /api/admin/events/{id} | Admin | | 200 AdminEventDto |
| POST | /api/admin/events | Admin | EventCreateDto | 201 AdminEventDto |
| PUT | /api/admin/events/{id} | Admin | EventUpdateDto | 200 AdminEventDto |
| PATCH | /api/admin/events/{id}/status | Admin | EventStatusUpdateDto | 200 AdminEventDto |
| GET | /api/admin/bookings | Admin | eventId, status, search, startDate, endDate, pageNumber, pageSize | 200 PagedResult of AdminBookingDto |
| GET | /api/admin/stats | Admin | | 200 AdminStatsDto |

## Auth

### POST /api/auth/register

New accounts always get the Client role.

```json
{ "fullName": "Mona Hassan", "email": "mona@example.com", "password": "P@ssw0rd123" }
```

Rules:

- `fullName`: 2 to 100 characters.
- `email`: a valid address that isn't already registered (409 if it is).
- `password`: 8 to 100 characters.

Response (login returns the same shape):

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAt": "2026-11-27T20:00:00Z",
  "user": {
    "userId": 7,
    "fullName": "Mona Hassan",
    "email": "mona@example.com",
    "role": "Client",
    "createdAt": "2026-11-27T18:00:00Z"
  }
}
```

### POST /api/auth/login

```json
{ "email": "mona@example.com", "password": "P@ssw0rd123" }
```

A wrong email or password returns 401.

### GET /api/auth/profile

Returns the `user` object shown above.

## Events

### GET /api/events

Returns active events that have not started yet, sorted by date. Past events are left out because they can no longer be booked (they can still be opened by id, for example from My Bookings). `search` matches the title or the location. `category` keeps only events of that category (capitalization does not matter); an unknown category returns 400.
If `startDate` is after `endDate`, the response is 400.

Example: `/api/events?search=cairo&startDate=2026-12-01&endDate=2026-12-31`

Category example: `/api/events?category=Sports&pageNumber=1&pageSize=12`

```json
{
  "items": [
    {
      "eventId": 3,
      "title": "Al Ahly vs Zamalek",
      "location": "Cairo International Stadium",
      "imageUrl": "https://example.com/images/derby.jpg",
      "category": "Sports",
      "eventDate": "2026-12-20T18:00:00Z",
      "ticketPrice": 150.00,
      "availableSeats": 412
    }
  ],
  "totalItems": 1,
  "pageNumber": 1,
  "pageSize": 10,
  "totalPages": 1
}
```

### GET /api/events/{id}

```json
{
  "eventId": 3,
  "title": "Al Ahly vs Zamalek",
  "description": "Egyptian Premier League derby.",
  "location": "Cairo International Stadium",
  "imageUrl": "https://example.com/images/derby.jpg",
  "category": "Sports",
  "eventDate": "2026-12-20T18:00:00Z",
  "ticketPrice": 150.00,
  "isActive": true,
  "totalRows": 10,
  "seatsPerRow": 50,
  "totalSeats": 500,
  "availableSeats": 412,
  "createdAt": "2026-11-20T10:00:00Z"
}
```

### GET /api/events/{id}/seats

Seats are ordered by row, then by seat number.

```json
[
  { "seatId": 101, "rowLabel": "A", "seatNumber": 1, "isBooked": false },
  { "seatId": 102, "rowLabel": "A", "seatNumber": 2, "isBooked": true }
]
```

## Bookings

### POST /api/bookings

```json
{ "eventId": 3, "seatIds": [101, 103, 104] }
```

Rules:

- 1 to 10 seats, with no duplicates (400).
- The event must exist and be active (404) and must not have started yet (400).
- All seats must belong to the event (400).
- If any seat is already booked, the request returns 409 and nothing is booked. The `detail` message names the taken seats, e.g. "The following seat(s) are already booked: A2. Please re-select." Refetch the seat map when this happens.
- Two people booking the same seat at the same moment: exactly one succeeds, the other gets the same 409.

Response: 201, with a `Location` header pointing to `/api/bookings/{id}`.

```json
{
  "bookingId": 55,
  "eventId": 3,
  "eventTitle": "Al Ahly vs Zamalek",
  "eventLocation": "Cairo International Stadium",
  "eventImageUrl": "https://example.com/images/derby.jpg",
  "eventCategory": "Sports",
  "eventDate": "2026-12-20T18:00:00Z",
  "bookingDate": "2026-11-27T18:05:00Z",
  "totalPrice": 450.00,
  "status": "Confirmed",
  "seats": [
    { "seatId": 101, "rowLabel": "A", "seatNumber": 1, "label": "A1" },
    { "seatId": 103, "rowLabel": "A", "seatNumber": 3, "label": "A3" },
    { "seatId": 104, "rowLabel": "A", "seatNumber": 4, "label": "A4" }
  ]
}
```

### GET /api/bookings/my

Returns the logged-in client's bookings as a paged result, newest first. Each item has the same shape as the POST response above.

Query: `status` (optional, `Confirmed` or `Cancelled`), `pageNumber`, `pageSize`.

Example: `/api/bookings/my?status=Confirmed&pageNumber=1&pageSize=10`

### GET /api/bookings/{id}

Clients can only view their own bookings; any other booking returns 403. Admins can view any booking. A missing booking returns 404.

### PATCH /api/bookings/{id}/cancel

No request body. Sets the status to Cancelled and frees the seats.

Errors:

- 403 if the booking belongs to someone else.
- 409 if the booking is already cancelled.
- 400 if the event has already started.

## Admin

### GET /api/admin/events

Same filters as `/api/events` (including `category`), plus `isActive`. Returns inactive events too.

Each item has the EventDetailDto fields plus:

```json
{ "hasBookings": true, "confirmedBookings": 12 }
```

When `hasBookings` is true, the edit form should disable `totalRows` and `seatsPerRow`.

### POST /api/admin/events

Creates the event and generates `totalRows` x `seatsPerRow` seats.

```json
{
  "title": "Amr Diab Live",
  "description": "New Year's concert.",
  "location": "New Administrative Capital Arena",
  "imageUrl": "https://example.com/images/amr-diab.jpg",
  "category": "Concerts",
  "eventDate": "2026-12-31T20:00:00Z",
  "ticketPrice": 1200.00,
  "totalRows": 5,
  "seatsPerRow": 10
}
```

Rules:

| Field | Rule |
|---|---|
| title | 3 to 150 characters |
| description | up to 1000 characters |
| location | up to 150 characters |
| imageUrl | optional; a full http or https link, up to 2048 characters. Leave it out, or send null or an empty string, for no image |
| category | required; one of the 8 categories listed at the top |
| ticketPrice | greater than 0 |
| totalRows | 1 to 26 |
| seatsPerRow | 1 to 100 |
| eventDate | must be in the future |

### PUT /api/admin/events/{id}

Takes the same body as create, and every field must be sent. Changing `totalRows` or `seatsPerRow` after bookings exist returns 409. Sending `imageUrl` as null or an empty string removes the image.

### PATCH /api/admin/events/{id}/status

```json
{ "isActive": false }
```

### GET /api/admin/bookings

Returns every booking in the system as a paged result, newest first.

Filters (all optional, and they can be combined): `eventId`, `status`, `search` (client name or email, ignoring capitalization), `startDate` and `endDate` (on the booking date, both days included), plus `pageNumber` and `pageSize`. A start date after the end date returns 400.

Example: `/api/admin/bookings?eventId=3&status=Confirmed&search=mona&pageNumber=1&pageSize=20`

Each item has the BookingResponseDto fields plus:

```json
{ "userId": 7, "clientName": "Mona Hassan", "clientEmail": "mona@example.com" }
```

Admins cancel bookings with `PATCH /api/bookings/{id}/cancel`.

### GET /api/admin/stats

Revenue counts confirmed bookings only. Occupancy rates are between 0 and 1.

```json
{
  "totalRevenue": 48250.00,
  "confirmedBookings": 120,
  "cancelledBookings": 9,
  "ticketsSold": 310,
  "totalEvents": 8,
  "activeEvents": 6,
  "totalClients": 54,
  "overallOccupancyRate": 0.27,
  "eventBreakdown": [
    {
      "eventId": 3,
      "title": "Al Ahly vs Zamalek",
      "eventDate": "2026-12-20T18:00:00Z",
      "isActive": true,
      "totalSeats": 500,
      "bookedSeats": 88,
      "occupancyRate": 0.176,
      "revenue": 13200.00,
      "confirmedBookings": 31
    }
  ]
}
```
