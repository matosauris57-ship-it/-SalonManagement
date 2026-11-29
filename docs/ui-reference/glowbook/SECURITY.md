# Glowbook — UI reference only (NOT production)

This folder is a **static HTML mock** included for information architecture and visual design.

## Do NOT

- Deploy these HTML pages as the salon application
- Use `login.html` / `signup.html` (they navigate to `index.html` with **no credential check**)
- Treat demo tables/KPIs as database schema or business rules
- Wire `assets/js/app.js` `data-demo` forms to production APIs

## DO

- Use screen inventory and CSS tokens as inspiration for `salon-frontend`
- Implement real auth against `Salon.API` (`/api/auth/login` + JWT + refresh)
- Keep role checks in React (`RequireAuth`) and on the API (`[Authorize]`)

## Production UI

The live app is **`salon-frontend`** (React + Vite), not this HTML pack.
