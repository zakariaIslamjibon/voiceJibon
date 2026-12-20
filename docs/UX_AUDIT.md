# Desktop inspection · 2026-12-20

The first portable publish could not load compiled XAML. Restoring App.xbf, MainWindow.xbf, Design.xbf and voiceJibon.pri in the publish target enabled actual launch and interaction. Package validation checks those files.

| Screen | Observed evidence | Further checks |
|---|---|---|
| [Home](screenshots/home-dark.jpg) | Dark navigation and starting actions | First run without models |
| [Speech](screenshots/speech-dark.jpg) | Generated a local result and displayed the waveform | Selection and keyboard focus after errors |
| [Timeline](screenshots/timeline-light.jpg) | Added a narration track and rendered a mix | Many tracks and large text |
| [Models](screenshots/models-light.jpg) | Local pack status in the light interface | Interrupted downloads and limited disk |
| [Transcript](screenshots/transcript.jpg) | English timed result | Accuracy, search and caption export |

The images document specific development builds. Later controls such as effects and update lookup were added after some captures. Light and dark modes were inspected. English application strings were reviewed separately from multilingual input. A complete two-theme sweep of every page, OS high contrast, Narrator and high-DPI checks remain open. Do not infer screen reader compliance from a screenshot.
