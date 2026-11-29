# Glowbook → Salon React UI map

Glowbook lives at **`docs/ui-reference/glowbook`** as a **static HTML reference only**.
Do not deploy it. Production UI is `salon-frontend` with JWT auth against Salon.API.

| Glowbook page | Salon React route / module | Status |
|---|---|---|
| `index.html` | `/dashboard` | Exists (Glowbook shell) |
| `appointments*.html` | `/bookings` | Exists |
| `diary.html` | `/calendar` | Exists |
| `clients*.html` | `/customers` | Exists |
| `stylists*.html` | `/staff` | Exists |
| `services*.html` | `/services` | Exists (+ categories API) |
| `retail*.html` | `/inventory` | Exists (API + page) |
| `salon-report.html` / `stylist-ranking.html` | `/reports`, commissions | Partial |
| `booking-rules.html` | Future settings module | Planned |
| `waitlist.html` | Future waitlist module | Planned |
| `activity.html` | `/auditlog` | Planned in nav |
| `team.html` / `login.html` | `/users`, `/login` | Exists (**real JWT** — not Glowbook form) |
| `look-book.html`, `client-messages.html` | Out of scope for v1 | Skip |

## Design system (applied in React)

Borrowed from Glowbook CSS into `salon-frontend/src/index.css`:

- Accent `#be185d`, soft pink surfaces, Italiana + Raleway + DM Mono
- Light/dark via `data-theme` + `ThemeProvider`
- Sidebar / top bar / auth split layout patterns

## Security rules

1. Never copy Glowbook `login.html` / `signup.html` into production (no credential check).
2. Never treat Glowbook demo tables as schema.
3. Auth only via `/api/auth/login` + refresh; roles enforced in `RequireAuth` **and** API `[Authorize]`.
4. Prefer hosting CSP headers in production (see `docs/FRONTEND_SECURITY.md`); avoid blocking Vite HMR with a meta CSP in dev.
