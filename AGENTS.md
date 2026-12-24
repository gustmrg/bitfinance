# Agent guide

See [CONTRIBUTING.md](CONTRIBUTING.md) for the workflow, commit format and pull requests.

## Local compute

Development happens on an 8 GB machine that several agent sessions may share. Running builds side by side makes it swap: backend and MCP checks that take under 50 seconds took 138 next to two other heavy commands.

- Run one build or test command at a time. Chain them in a single call instead of sending parallel calls.
- Check for another session's work first, and wait if there is any: `pgrep -fl 'dotnet (build|test|publish|format)|vitest|vite build'`.
- Check only the app you changed. Pull request CI covers the rest, so do not repeat its checks on `main` after a merge.
- `dotnet test` also builds, so do not run `dotnet build` before it. Add `--no-build` to run tests again without code changes.
- `pnpm build` also type-checks, so do not run `tsc` separately.
- Check C# formatting with `dotnet format whitespace apps/<app> --folder --verify-no-changes`. It does not load the projects, unlike `dotnet format <solution>`.
- Do not start Docker for the Alloy configuration or the telemetry smoke test. The Observability workflow runs them on pull requests.

| App | Command, from the repository root |
|---|---|
| Backend | `dotnet test apps/backend/BitFinance.sln` |
| MCP server | `dotnet test apps/mcp-server/tests/BitFinance.MCP.UnitTests` |
| CLI | `dotnet test apps/cli/tests/BitFinance.Cli.UnitTests` |
| Frontend | `cd apps/frontend && pnpm format:check && pnpm lint && pnpm test && pnpm build` |
