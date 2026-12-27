# AaoSaharaBane staging architecture for VAPT

This note is for a grey-box test of a staging build. It is not a penetration-test report.

## Hosts

- Site: Azure Static Web App for the React client.
- API: Azure App Service, base path `/api/v1`.
- Local development: site `http://localhost:5180`, API `http://localhost:5300`. Vite proxies `/api` to the API.

## Roles

Family, Caregiver, AgencyAdmin, HospitalCoordinator, PlatformAdmin, PlatformVerifier, PlatformSupport, Elder.

The site sends the wrong role back to login. The API uses role attributes and ownership checks on family, caregiver, agency, and hospital records.

## Session

- Login is email or mobile plus password.
- Admin, verifier, support, hospital, and caregiver then enter a 6-digit code. The code lasts 10 minutes and is single-use.
- The access token stays in browser memory and is sent as `Authorization: Bearer`.
- The refresh token is an HttpOnly cookie named `ss_refresh`, path `/api/v1/auth`. The database stores a SHA-256 hash of that token.
- Admin refresh lasts 1 day. Other roles last 14 days. Refresh rotates and revokes the previous token.
- Refresh and logout reject an `Origin` or `Referer` that is not in `Cors:Origins`.

## Files

Uploads go through the API. The store accepts JPEG, PNG, WebP, and PDF by file bytes. Keys are GUIDs. KYC and organisation files open only after an ownership or review-desk check. Responses send `X-Content-Type-Options: nosniff` and a safe `Content-Disposition`.

## Staging accounts

Create these only when `ASPNETCORE_ENVIRONMENT=Staging` and `Seed:StagingUsers=true`. Set `Seed:StagingPassword` on the host. Do not use the local `@sevasetu.local` demo set.

| Role | Email |
| --- | --- |
| Family | vapt-family@aaosaharabane.test |
| Nurse | vapt-nurse@aaosaharabane.test |
| Agency | vapt-agency@aaosaharabane.test |
| Hospital | vapt-hospital@aaosaharabane.test |
| Admin | vapt-admin@aaosaharabane.test |
| Verifier | vapt-verifier@aaosaharabane.test |
| Elder | vapt-elder@aaosaharabane.test |

Hospital, nurse, admin, and verifier login need WhatsApp or SMTP configured so the one-time code is delivered. The login response does not include the code outside Development.

## Launch check

`GET /api/v1/admin/launch-check` as PlatformAdmin lists any remaining known demo emails (`admin@`, `verifier@`, `family@`, `nurse@`, `attendant@`, `attendant2@`, `agency@`, `hospital@`, `elder@`, `hospnurse@` at `sevasetu.local`). Phone registrations that use `{mobile}@sevasetu.local` are not treated as demo logins.

Confirm App Service overrides `Jwt:Key` and does not set `Seed:DemoUsers`.

## OpenAPI

Development and Staging serve `/openapi/v1.json`.
