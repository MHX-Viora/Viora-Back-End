# Permanent Mini App domain verification — 2026-12-14

## Behavior
- Successfully verified domains stay valid until explicitly revoked, failed by a
  manual recheck, or replaced according to the existing hostname/snapshot rules.
- Existing `Verified` records are accepted even when their historical `ExpiresAt`
  has passed. Pending/failed challenge deadlines remain enforced.
- Catalog/detail, production eligibility/policy, Auth Bridge, sandbox binding and
  checks, and review/publication readiness now use the same lifetime policy.
- Integration returns `expiresAt: null` for verified domains. Downloading their
  proof file no longer revokes/regenerates it just because the old deadline passed.
- Preserve the database expiry column as challenge deadline/history and retain
  existing concurrency fingerprints. No schema or production data changes.

## Verification
- Four new regression scenarios failed against the previous policy.
- Final focused run: 66 passed, including legacy expired verification, real-user
  production Bridge review/publish/login/unpublish, pending expiry, wrong hostname,
  failed proof, regeneration and revocation during approval/publishing/restoration.
- Backend build succeeded.
- Read-only transaction against the configured current database using the new
  catalog/detail services returned both `Nghệ Thuật Số` and `Cổng luật Việt Nam`,
  with `canOpen: true` and `loginAvailable: true`. Transaction rolled back; the
  temporary diagnostic project was removed.
- Full suite: 826 passed, 6 failed, 1 skipped (833 total). All changed regression
  cases passed. The complete suite is not green; failures are outside the changed
  lifetime behavior:
  - Documentation DTO schema omits `appVersion`.
  - Two MiniAppService tests expect the retained `MiniAppClientSecrets` table
    to be absent.
  - Catalog migration fixture publishes before the `MiniAppBridgeSessions`
    migration exists (`42P01`).
  - Disabled Sandbox auto-login expects 401 but the route returns 404.
  - Advertisement duration test expects a validation exception that is not thrown.
  Four documentation/service/migration failures also reproduced in isolation.
  No unrelated fixes were included. Generated test reports were removed after
  validation at the user's request; the results above are retained for handoff.

## Rollout
Deploy the updated backend to activate the change. Existing records require no
SQL update or verification retry. This task did not deploy or modify live data.
Rollback restores the prior expiry filtering; no database rollback is necessary.
Permanent verification no longer periodically proves continued domain ownership;
domain transfers require operator revocation or an explicit manual recheck.
