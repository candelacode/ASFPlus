# Security policy

If you find a vulnerability in ASFPlus, please do not open a public issue.
Instead, report it privately through
[GitHub's private vulnerability reporting](../../security/advisories/new)
on this repository so it can be fixed before disclosure.

As a general rule, never share bot credentials (`SteamPassword`), IPC passwords,
or full bot configs when reporting anything. The plugin itself never logs
request bodies, template payloads, or credentials; please apply the same care
when attaching logs.

This plugin relies on [ArchiSteamFarm](https://github.com/JustArchiNET/ArchiSteamFarm)
for networking and authentication. Vulnerabilities in ASF itself belong to
[ASF's security process](https://github.com/JustArchiNET/ArchiSteamFarm/blob/main/.github/SECURITY.md).
