---
name: verify
description: Build, launch, and drive the AppointMe stack to verify a change end-to-end at its runtime surface.
---

# Verifying AppointMe changes at runtime

## Launch

```bash
cd src/AppointMe.Aspire && dotnet run   # run in background; needs Docker up
```

API is reachable on `https://localhost:7233` after ~20–30s (poll `GET /api/v1/me`, returns 200 anonymous).
Frontend (Vite, proxies `/api` to the backend) on `https://localhost:5173`. Keycloak on `https://localhost:8082`.
All local certs are self-signed — always `curl -k`.

## Getting an authenticated cookie session without a browser

Demo mode is enabled in local dev. One curl call signs in and fills a cookie jar:

```bash
curl -sk -c jar.txt "https://localhost:7233/api/v1/login/demo"      # 302 = success, sets appointme.auth
curl -sk -b jar.txt -c jar.txt https://localhost:7233/api/v1/me     # confirm isAuthenticated:true; refreshes XSRF-TOKEN
```

## Antiforgery (CSRF) notes for mutations

Every GET issues `XSRF-TOKEN` (readable) + `appointme.csrf` (HttpOnly) cookies. Unsafe methods under
`/api`, anonymous ones too, require header `X-XSRF-TOKEN: <XSRF-TOKEN cookie value>` or they 400 with
title "Antiforgery Validation Error". Bearer requests are exempt. Tokens are identity-bound — after
login/logout, refresh via any GET before mutating:

```bash
TOKEN=$(grep XSRF-TOKEN jar.txt | awk '{print $NF}')
curl -sk -b jar.txt -H "X-XSRF-TOKEN: $TOKEN" -X POST https://localhost:7233/api/v1/<route> ...
```

## Company

Most endpoints work for one company and answer 403 without an `X-Company-Id` header. The demo user's companies are in
`GET /api/v1/me`. In a new database there are none; create one with
`POST /api/v1/onboarding` and `{"companyName":"Verify Ltd","timeZone":"Europe/London"}`:

```bash
COMPANY=$(curl -sk -b jar.txt https://localhost:7233/api/v1/me | jq -r '.companies[0].companyId')
curl -sk -b jar.txt -H "X-Company-Id: $COMPANY" https://localhost:7233/api/v1/customers
```

## Useful anonymous surfaces

- `GET /alive` — 200 `Healthy` once the process is up; `GET /health` — also needs the database (503 `Unhealthy` without it).
- `GET /api/v1/me` — anonymous-friendly, cheap auth-state check.
- `POST /api/v1/signup` — anonymous mutation, handy for exercising middleware without login
  (an empty `{}` body returns 400, "Failed to read parameter …").
- `POST /api/v1/logout` — real authenticated mutation; 200 with `{ redirectUrl }` (the Keycloak
  end-session URL the SPA navigates to) on success, and it cleans up the demo session.

## Gotchas

- Stop the Aspire process when done if it wasn't running before you started.
- `/admin/jobs` (Hangfire) redirects (302) when unauthenticated — not an error.
