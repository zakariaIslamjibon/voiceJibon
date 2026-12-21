# Desktop inspection · 2026-12-20

**Checkpoint recovery on 2026-12-21.** Before the fix, swapping a synthetic profile twice left a generic restore message in place of the three-epoch report. In an isolated WinUI preview, trained three synthetic recordings on CPU, restored epoch 2 and inspected the two graph rows and summaries. Closed the preview, reopened My voices and restored epoch 3. Three rows returned. Both additional recordings stayed selected and trained playback stayed off. Independent checks of both safetensors files matched the report lengths, ordered recording IDs and final validation losses of 0.31847 and 0.31846. Single-reference and multi-take selection changes were covered by isolated desktop tests. No user recordings or private library were used.

**Studio on 2026-12-21.** An isolated preview opened a 9.772 s synthetic Bengali clip with seven inserted near-full samples. The first display rounded a slightly negative peak to negative zero. After correcting the display and fractional window timing, the summary showed 0.0 dBFS, all seven samples, and a 1.70 s quiet run at 2.50 s. The two buttons changed the playback slider to 2.500 and 6.91469 seconds. The trim start remained zero. Tests cover a partial final window, cross-buffer quiet passages, a silent clip and the 300 ms boundary at 22,050 Hz.

**Follow-up on 2026-12-21.** The isolated WinUI build used three local synthetic references. Selected the additional recordings in My voices, started multi-take training with three epochs, and inspected the report, validation graph and saved metrics at 1146 × 793. After closing and reopening the preview the profile still showed peak, near-full-scale percentage and quiet-window counts for each epoch. No personal recordings or screenshots were published. Small changes in loss were legible in the numeric labels but visually indistinguishable on the zero-based bars.

The first portable publish could not load compiled XAML. Restoring App.xbf, MainWindow.xbf, Design.xbf and voiceJibon.pri in the publish target enabled actual launch and interaction. Package validation checks those files.

| Screen | Observed evidence | Further checks |
|---|---|---|
| [Home](screenshots/home-dark.jpg) | Dark navigation and starting actions | First run without models |
| [Speech](screenshots/speech-dark.jpg) | Generated a local result and displayed the waveform | Selection and keyboard focus after errors |
| [Timeline](screenshots/timeline-light.jpg) | Added a narration track and rendered a mix | Many tracks and large text |
| [Models](screenshots/models-light.jpg) | Local pack status in the light interface | Interrupted downloads and limited disk |
| [Transcript](screenshots/transcript.jpg) | English timed result | Accuracy, search and caption export |

The images document specific development builds. Later controls such as effects and update lookup were added after some captures. Light and dark modes were inspected. English application strings were reviewed separately from multilingual input. A complete two-theme sweep of every page, OS high contrast, Narrator and high-DPI checks remain open. Do not infer screen reader compliance from a screenshot.
