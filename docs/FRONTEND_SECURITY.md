# Frontend security notes

## Auth

- Tokens live in `localStorage` key `salon_auth` (access + refresh + role + email + expiry).
- `authUtils` validates shape and expiry; corrupt payloads are cleared.
- Axios attaches `Authorization: Bearer` and refreshes on `401` once; failure clears session and redirects to `/login`.
- `RequireAuth` gates routes by session + optional role list. API policies remain authoritative.
- Login uses `saveAuth` only — never Glowbook HTML demo forms.

## What not to ship

- `docs/ui-reference/glowbook/**` as a hosted app
- Hard-coded demo credentials in the SPA
- Trusting client role alone for sensitive actions

## Recommended production headers (host / reverse proxy)

```
Content-Security-Policy: default-src 'self'; connect-src 'self' https://YOUR_API_HOST; img-src 'self' data: https:; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com data:; script-src 'self'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'; object-src 'none'
Referrer-Policy: strict-origin-when-cross-origin
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
Permissions-Policy: camera=(), microphone=(), geolocation=()
```

Do not put a strict CSP `<meta>` in Vite `index.html` during local development — it breaks HMR.

## XSS / storage

- Prefer API-driven data; avoid `dangerouslySetInnerHTML`.
- Treat anything in `localStorage` as readable by XSS — keep CSP tight in production and sanitize user-facing HTML.
