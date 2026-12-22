# Outstanding issues

## The projects target .NET 8

Support for .NET 8 ended in November 2026, so it no longer gets security fixes. The migration to .NET 10 was deliberately deferred.

- **Act when:** a dependency needs a later version, a vulnerability is reported in .NET 8, or either .NET project next gains a feature.
- **Done when:** every project targets `net10.0`, `.vscode/launch.json` points at the new output folder, and the CI workflow no longer installs .NET 8.
