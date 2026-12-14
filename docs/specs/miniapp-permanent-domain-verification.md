# Permanent Mini App domain verification

## Objective and accepted scope
User approved permanent verification for successfully verified domains, including
existing records with elapsed expiry dates. Keep hostname matching, revocation,
developer/publication checks and pending challenge expiry. No database migration
or production data rewrite is needed; deployment activates the new policy.

## Structure and conventions
Use existing C# services in `Viora.Infrastructure/Developers`, xUnit tests in
`Viora.Application.Tests`, and existing status checks, for example
`proof is { Status: MiniAppDomainStatus.Verified, RevokedAt: null }`.
Keep persisted `ExpiresAt` for challenge deadlines and historical compatibility.
Expose null expiry for verified domains through the existing nullable DTO field.

## Ordered tasks and verification
1. Add regression tests for legacy expired verified domains in catalog, integration,
   sandbox and Bridge. Verify they fail against the old policy.
2. Remove verified-proof expiry checks across catalog, launch, Bridge, sandbox,
   readiness and publishing. Preserve pending/failed challenge deadlines and
   manual recheck, hostname-change and regeneration behavior.
3. Update old expiry-policy tests: verify permanent availability and retain
   explicit revocation, failed proof and wrong-host coverage.
4. Run focused tests, then the full suite and backend build. Review the diff and
   record deployment expectations in `docs/handoffs`.

Completed: focused tests 66/66; build successful; read-only live-data service
check returned both existing apps. Full suite: 826 passed, 6 unrelated failures,
1 skipped. Details and deployment boundary are recorded in the handoff.

Commands (repository root):
`dotnet test Viora.Application.Tests/Viora.Application.Tests.csproj --no-restore --filter FullyQualifiedName~PermanentDomainVerification --verbosity quiet`
`dotnet test Viora.Application.Tests/Viora.Application.Tests.csproj --no-restore --verbosity quiet`
`dotnet build viora-BE/viora-BE.csproj --no-restore --verbosity quiet`

## Boundaries and acceptance
No new dependencies, schema changes, auth/session lifetime changes or automatic
verification of pending/failed/revoked records. Existing verified domains remain
usable beyond the legacy 30-day deadline, while revocation and hostname checks
still block catalog visibility and access. Production rollout is separate from
local source verification.
