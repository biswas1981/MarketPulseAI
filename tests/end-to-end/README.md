# End-to-end tests

Playwright or similar browser automation will be added in a later prompt.

Manual smoke test after `scripts\start-dev.ps1`:

1. http://localhost:5080/api/health — `status` is `ok`
2. http://localhost:5080/health/ready — healthy database checks
3. http://localhost:5174 — dashboard navigation loads all sections