# Windows widget development

- Define observable acceptance criteria before changing behavior. Run `./tools/verify.ps1` for the Release build and all four test groups.
- Tests use injected power, receiver and rendering functions. The application and `--probe` access real hardware. Keep hardware checks explicit.
- For significant changes, request fresh read-only review of the diff and acceptance evidence. Verify again after fixes.
- Use separate worktrees for independent writers and verify the combined result.
