# Security
Please report vulnerabilities privately to the maintainer. Use [private vulnerability reporting](https://github.com/zakariaIslamjibon/voiceJibon/security/advisories/new). Never attach sensitive audio, personal datasets, tokens or a library database to public issues.

Use a trusted local Windows account. Data is stored unencrypted with the user's filesystem permissions in %LOCALAPPDATA%\voiceJibon. Model downloads contact Hugging Face and its delivery providers only on request. A manual release check contacts api.github.com. Opening release notes uses your browser. Imported files are processed locally. Keep exported files outside synced folders if private. No accounts, telemetry, API keys or cloud speech services are required.

The internal server binds an ephemeral IPv4 loopback port. A fresh 256-bit bearer secret travels via an inherited pipe. HTTP and WebSocket checks reject browser origins and compare tokens. The client disables proxying and redirects. Never expose or proxy this port. Other processes with access to your Windows account are outside this trust boundary.

Use trusted local media. FFmpeg runs without a shell, using a restricted input protocol and explicit formats. It and model runtimes are native parsers running as the user, without OS isolation. Do not distribute runtime binaries before the gates in docs/Audit.md pass.
