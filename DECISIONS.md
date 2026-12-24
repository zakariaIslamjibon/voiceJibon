# Engineering decisions

- Keep the native interface inventory separate from the workflow ledger. Preserve the original editor, ordinary library and private data boundaries. Use a separate approval build profile and exclude the automated capture entry point from that build. The later development mandate permits functional work without changing the visual approval record.

- Use the installed Codex CLI for optional development only. Keep PowerShell entry points and one Python standard-library dispatcher. Read a small priority overlay over the existing ledger. Store checkpoints outside the repository. Preserve work in detached worktrees and require independent review of a specific commit before the publication checks. Run bounded batches without changes to account trust or sandbox permissions.

- Use native unpackaged WinUI 3 on Windows x64. Explicitly publish compiled XAML and PRI resources. Keep the SQLite workspace outside the per-user installation directory.
- Run a private, isolated CPython child for ONNX, PyTorch and Whisper. Exchange a short-lived bearer token over pipes. Default to CPU. Allow opt-in DirectML for speech and OpenVoice conversion and a separate optional CUDA runtime for PyTorch updates. Keep the variable-length speaker encoder on CPU after a native failure during resumed training. No implicit remote fallback.
- Separate model downloads from source distribution. Require verified hashes and explicit acceptance for noncommercial Bengali synthesis. Use only authorized reference recordings.
- Keep the English interface separate from the language of input or generated media. Use the existing project waveform and wordmark. Use public product descriptions for functional research.
- License original code under AGPL-3.0-only. Publish a source preview while native runtime redistribution, signing and upgrade tests remain open. Never install unverified updates.
