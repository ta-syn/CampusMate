## Summary

<!-- Briefly describe what this pull request changes and why. -->

## Changes Made

-

## Verification Checklist

- [ ] `dotnet format CampusMate.sln --verify-no-changes` exits `0`
- [ ] `dotnet build CampusMate.sln -c Debug` and `-c Release --no-incremental` pass with `0` warnings / `0` errors (`latest-recommended` analyzers active)
- [ ] `dotnet test CampusMate.sln -c Debug --no-build` passes cleanly (`176+` tests, isolated temp DBs only)
- [ ] Checked Obsidian Light & Dark contrast plus `<Button>` accessibility (`AutomationProperties.Name` / label) if `.axaml` changed
- [ ] Preserved SQLCipher `.dbkey` / `FileSecurityHelper` (`0600`) / `SyncTombstone` invariants if persistence or entities changed
- [ ] Updated affected `.md` documentation with zero broken relative links
