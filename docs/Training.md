# Voice training on Windows

## Remaining time · 27 December 2026

The Windows training report separates setup, updates, validation and checkpoint saving. Each attempt starts a fresh clock after preparation and baseline validation. The last three complete epochs include validation and checkpoint writes. When the slowest duration is at most 1.4 times the fastest, the engine projects the median across remaining epochs and subtracts current elapsed time. A stall over 1.5 times the median or a projection under a second hides the estimate. Cancellation, completion, failure and a CPU retry after CUDA allocation failure clear the old estimate.

Two local CPU checks used only synthetic Piper speech with the existing OpenVoice converter. Both single-reference and multi-take adaptation stopped after five saved epochs and completed ten more on resume. The first resumed epoch was six. At the start of epoch nine in the multi-take run, the observed estimate was seven seconds and the remaining elapsed time was 6.14 seconds. The single-reference run finished its ten additional epochs in under one second after the first observed update and showed no countdown. These are local timing observations. Longer runs, the native on-screen countdown and actual CUDA fallback need further testing. No speaker quality or full-model training claim follows from these checks.

## Save training metrics

Open **Training dashboard**, expand **Epoch report and recordings** for the desired checkpoint and choose **Export metrics**. Save a local CSV file. This includes all epochs in the matching report, even if the graph shows only the last ten. The seven columns give epoch, training loss, validation loss, linear peak, percentage near full scale, quiet windows and total validation windows. Missing optional measurements stay empty. Numeric values use a decimal point regardless of Windows language.

The file contains no recording names, identifiers, paths, audio or weights. Treat the file as private. There is no export button for a text-only legacy summary or unmatched report. If the checkpoint changes, reopen the dashboard before exporting. A restore switches the report with its weights.

## Single-reference checks

New single-reference checkpoints include a local fingerprint of the decoded PCM used for training, up to the first 30 seconds. Resume compares that audio before extracting features. Each epoch checks again before publishing weights. A changed sample stops that resume. Restore the matching recording or start a new run after confirming permission. Older checkpoints without this fingerprint retain their existing resume path with a warning. After the next completed epoch, the new file carries the fingerprint.

The 224-weight path evaluates held-out windows before training and after each epoch. It reports validation loss, linear peak, the proportion of near-full samples and quiet window counts. Nonfinite or entirely quiet validation output cannot replace a good checkpoint. These windows come from the same recording. An independent validation recording requires multi-take training.

A CPU test using synthetic speech measured validation loss 0.25956 then 0.25927 across an initial and a resumed epoch. A second test measured 0.26558 and 0.26540. In that run all six validation windows contained signal. Replacing one PCM sample prevented a further resume and left both weight files byte-identical. After restoring the audio, trained inference produced a 2.29-second clip. The multi-take CPU check also verified changed decoder weights, held-out metrics, ordered recordings and cancellation. These reconstruction tests do not establish speaker likeness.

## Start a session

Open Voice training from My voices with OpenVoice V2 installed. Use Training dashboard to review the held-out report or choose Compare speech. Generating the two comparison items leaves the playback setting unchanged. Work only with a speaker who has explicitly authorized both training and synthetic use. Use the recording guide for practice. Record at least three different passages in a quiet room or import authorized recordings. Give each take a distinct name.

## Build a dataset

1. In Voice training select a profile and Multi-take training. The profile is the first training take and owns the resulting checkpoint.
2. Select 2–11 additional recordings of the same person. The last checked row in displayed order is the validation recording. Keep its words different from the training material.
3. Choose Analyze takes and confirm permission. Each mono 22,050 Hz recording must be 5–120 seconds long. The engine rejects exact duplicates, invalid samples, over 1% near full scale and fewer than four usable windows. Quiet windows with standard deviation at most 0.005 are dropped. Up to eight approximately one-second windows per take are sampled evenly. Review music, overlapping voices and background noise by ear. The checks cannot establish speaker identity or consent.
4. Begin with one additional epoch and a learning rate of 0.0001. Start training. Inspect validation loss and listen to the same test sentence with the checkpoint disabled and enabled. Lower validation loss measures reconstruction, not likeness. A training run can degrade a voice.

## Read the held-out audio report

Multi-take training checks the actual decoder output for the reserved take before training and after each epoch. The active checkpoint selects its own report and validation graph. A new run or resume starts a fresh series. The graph shows up to ten epochs from that series.

* Peak is the maximum absolute sample value on a linear scale. The near-full-scale percentage counts samples with absolute value at least 0.999. It cannot detect peaks between samples.
* Quiet windows have standard deviation at or below 0.005. A review prompt appears for any quiet output window or more than 1% of samples near full scale. Listen to a fresh sentence before enabling the checkpoint.
* Empty or nonfinite output stops the job. If every validation window is quiet after an epoch, that epoch is rejected before replacing the last saved weights. A run without previous weights can finish without any checkpoint on failure.

The report covers sampled validation windows only and measures signal levels. Human speaker similarity and intelligibility need separate testing.

## How it works

The local worker runs the pinned OpenVoice converter. It averages embeddings from the training takes and leaves the last take out of that average and all weight updates. Each training example uses its own source embedding and the pooled target. The speaker encoder and early decoder remain frozen. A PyTorch implementation of the final residual pair of decoder branch 11 and the output convolution trains 22,816 parameters with two STFT resolutions. Updated tensors are inserted into the ONNX graph at inference. No transcript is required by this reconstruction objective. The original single-reference mode trains only the final 224 weights.

This is speaker-specific fine-tuning. It does not create a standalone text-to-speech model or provide independently certified professional quality. A grapheme-to-speech engine and the base OpenVoice weights are still necessary. The workflow does not include a speaker verification service, extensive corpus curation or a human listening benchmark.

## Hardware

The default is CPU. The optional [CUDA runtime](Acceleration.md) can move loss calculation, gradients and parameter updates to a compatible NVIDIA GPU. The training report identifies the device. Keep the CPU selected if your system cannot load the optional libraries. Frozen feature extraction remains on CPU.

## Recovery and privacy

Cancel at any time. Work stops between compute operations. A completed epoch writes a temporary safetensors file before replacing the current checkpoint. One previous version is kept. Resume requires the same dataset in the same order for multi-take training. Changed recordings, changing modes or reordered takes require a fresh run. Starting training or restoring weights switches off trained playback. Restore previous exchanges the current and backup checkpoints. Repeat to switch back. Export a copy before a longer run if an older version matters.

Each new checkpoint carries a random revision tag. A local `.history.json` file maps SHA-256 digests to metrics and ordered recording IDs. It is written before weight rotation and holds up to three reports covering the incoming and two existing files. Only the two checkpoint files can be used. Back up this file privately with the profile. Export checkpoint copies only the weights file. Keep the app and engine versions together.

Older profiles can retain their existing text report for the original active file. A previous version with no matching history displays a warning and clears the take selection. Missing reports cannot be reconstructed. If the history is damaged, preserve a copy outside the audio directory before moving it aside. Training can then create a fresh history. A complete interrupted restore copy can be retried. A mismatched staging file requires manual review. No power-loss guarantee is made across the filesystem and database.

Files stay in the local voiceJibon audio directory. The multi-take checkpoint contains a speaker embedding, learned tensors, dataset digest, epoch and validation loss. Treat it like a personal recording. Removing an additional take does not erase information already learned. Delete the owning profile to remove its local checkpoint pair. Remove separate exports and backups independently. Do not upload datasets or weights to public issue reports.

## Verification

On 2026-12-21 a three-epoch CPU run on synthetic references was restored to epoch 2, reopened and restored to epoch 3. Independent reads confirmed matching epochs, validation values and ordered IDs for both files. See [the desktop check](UX_AUDIT.md). The isolated tests cover a staged swap, a partial copy, legacy data, malformed JSON, repeated identical tensors and interruption after the history write. The model test checks both reports across resume and renders an unseen sentence.

On 2026-12-21, three synthetic takes in the isolated WinUI build produced six held-out windows. CPU validation loss moved from 0.31932 to 0.31846 over three epochs. The final peak was 0.745 with 0.000% near full scale and no quiet windows. Reopening My voices after restarting the app showed all three epoch summaries. A separate CUDA run used five validation windows and reached 0.33033 after resume with peak 0.788 and no quiet windows. These different synthetic samples cannot establish a device quality ranking.

The development test creates three distinct synthetic recordings, rejects a changed dataset on resume, checks the two residual convolutions and output weights changed, verifies the prior checkpoint, and renders an unseen sentence. The active-job cancellation test verified the saved checkpoint bytes remained unchanged. Tests also cover duplicate, silent and clipped recordings and invalid authorization. The initial reference run measured validation loss 0.30181 before adaptation, 0.30075 after epoch 1 and 0.30068 after a resumed epoch. These are synthetic measurements on the reference Windows CPU. No private voice was used.

### Interrupted checkpoint writes

An unavailable active file or a damaged active checkpoint must leave the previous usable weights intact. If both rotation and rollback fail, preserve the active, previous and .backup-pending files together with their local history. Keep copies private. Review them before moving the pending file away from the audio folder. Further writes and restoration are blocked while it remains there. Confirmed local reference deletion includes pending weight and report files.

On 24 December 2026 the injected file failures passed separately from local model tests. A bounded CPU run with three synthetic recordings exercised adaptation, held-out diagnostics, resume, cancellation and trained inference. A separate engine test also exercised reference conversion and a single-reference update. No personal training data or identity score was used.
