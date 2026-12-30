---
paths:
  - "src/Aurora.Coinly.Application/Authentication/**/*.cs"
  - "src/Aurora.Coinly.Application/Abstractions/Authentication/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Authentication/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Configurations/UserTokenConfiguration.cs"
  - "src/Aurora.Coinly.Domain/Users/**/*.cs"
  - "src/Aurora.Coinly.Api/Endpoints/Authentication/**/*.cs"
---

# Authentication and user tokens

The `User` aggregate itself (passwords, roles, `IsActive`) is in `domain-model.md`. The endpoints are `auth/login`, `auth/refresh` (both anonymous) and `auth/change-password`. There is no registration and no logout: the first user is created on startup from the `Bootstrap` section (`startup-and-migrations.md`).

## No secrets in `user_tokens`

- The refresh token is stored only as `RefreshTokenHash`: SHA-256, lowercase hex, 64 chars, unique index. Handlers hash the presented value with `ITokenProvider.HashRefreshToken` and look it up by hash. The token is 64 random bytes, so it needs no salt and no slow hash.
- The JWT is never stored; `AccessTokenId` holds its `jti`, so access tokens could be revoked later without storing them.
- `ITokenProvider.CreateToken` returns `IssuedToken`: the `IdentityToken` for the client plus the id and the hash to persist. Don't add persistence fields to `IdentityToken`: it is serialized as the login and refresh response body.

## Redeeming a refresh token once

- Refresh rotates: it revokes the presented token and issues a new one in the same `SaveChangesAsync`. `UserToken` carries the `xmin` concurrency token (`concurrency.md`), so when two requests present the same token only one wins; the other gets `InvalidRefreshToken` and its new token is rolled back.
- Change password revokes every active token. If one was rotated meanwhile it answers `ConcurrentSessionChange` (409), and the client's retry also revokes the rotated one.
- A replayed (already revoked) refresh token is only rejected. It doesn't revoke the user's other sessions.

## Load only the tokens you need

Never `.Include(u => u.Tokens)` unfiltered: the history grows with every login and refresh, and nothing deletes old rows. Use a filtered include: the presented token (`t.RefreshTokenHash == hash`, in Refresh) or the active ones (`!t.IsRevoked && t.RefreshTokenExpiresOnUtc > utcNow`, in ChangePassword).

## Status codes

- `InvalidCredentials` and `InvalidRefreshToken` are `BaseErrorType.Unauthorized` → 401. Every reason to refuse a login or a refresh returns that same error, so the response doesn't reveal which one it was.
- A wrong current password in change password is `InvalidCurrentPassword` (`Validation`, 400), not 401: the caller is authenticated, and a 401 would make a client that renews its session automatically believe it expired.

## Rate limit

`auth/login` and `auth/refresh` require `RateLimitingExtensions.AuthPolicy`: 10 requests per minute and client IP (`RateLimiting:Auth`), **shared by both**, and a 429 after that. A new anonymous endpoint gets the policy too. It depends on the real client IP: see the forwarded headers note in `startup-and-migrations.md`.

## Known gaps

Don't assume any of these exists; each is a deliberate piece of work.

- **Access tokens outlive revocation.** An access token stays valid until it expires (`Jwt:LifeTimeInMinutes`, plus the default 5-minute `ClockSkew`) after a password change or deactivation: requests check neither its `jti` nor `IsActive`.
- **No lockout.** The rate limit is per IP, so it doesn't stop attempts on one account from many addresses. Change password has no limit.
- **No cleanup of `user_tokens`.** A job would filter by `RefreshTokenExpiresOnUtc`, which is already indexed.
