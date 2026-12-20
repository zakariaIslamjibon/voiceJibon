# Voice training on Windows

Use My voices with OpenVoice V2 installed. Work only with a speaker who has explicitly authorized both training and synthetic use. Use the recording guide for practice. Record at least three different passages in a quiet room or import authorized recordings. Give each take a distinct name.

## Build a dataset

1. In Voice training select a profile and Multi-take training. The profile is the first training take and owns the resulting checkpoint.
2. Select 2–11 additional recordings of the same person. The last checked row in displayed order is the validation recording. Keep its words different from the training material.
3. Choose Analyze takes and confirm permission. Each mono 22,050 Hz recording must be 5–120 seconds long. The engine rejects exact duplicates, invalid samples, over 1% near full scale and fewer than four usable windows. Quiet windows with standard deviation at most 0.005 are dropped. Up to eight approximately one-second windows per take are sampled evenly. Review music, overlapping voices and background noise by ear. The checks cannot establish speaker identity or consent.
4. Begin with one additional epoch and a learning rate of 0.0001. Start training. Inspect validation loss and listen to the same test sentence with the checkpoint disabled and enabled. Lower validation loss measures reconstruction, not likeness. A training run can degrade a voice.

## How it works

The local worker runs the pinned OpenVoice converter. It averages embeddings from the training takes and leaves the last take out of that average and all weight updates. Each training example uses its own source embedding and the pooled target. The speaker encoder and early decoder remain frozen. A PyTorch implementation of the final residual pair of decoder branch 11 and the output convolution trains 22,816 parameters with two STFT resolutions. Updated tensors are inserted into the ONNX graph at inference. No transcript is required by this reconstruction objective. The original single-reference mode trains only the final 224 weights.

This is speaker-specific fine-tuning. It does not create a standalone text-to-speech model or provide independently certified professional quality. A grapheme-to-speech engine and the base OpenVoice weights are still necessary. The workflow does not include a speaker verification service, extensive corpus curation or a human listening benchmark.

## Hardware

The default is CPU. The optional [CUDA runtime](Acceleration.md) can move loss calculation, gradients and parameter updates to a compatible NVIDIA GPU. The training report identifies the device. Keep the CPU selected if your system cannot load the optional libraries. Frozen feature extraction remains on CPU.

## Recovery and privacy

Cancel at any time. Work stops at the next checkpoint between compute operations. A completed epoch writes a temporary safetensors file before replacing the current checkpoint. One previous version is kept. Resume requires the same dataset in the same order for multi-take training. Changed recordings, changing modes or reordered takes require a fresh run. The checkbox for using a trained voice is switched off when a new checkpoint is observed. Restore previous switches the current and backup checkpoints. Export a copy before a longer run if an older version matters.

Files stay in the local voiceJibon audio directory. The multi-take checkpoint contains a speaker embedding, learned tensors, dataset digest, epoch and validation loss. Treat it like a personal recording. Removing an additional take does not erase information already learned. Delete the owning profile to remove its local checkpoint pair. Remove separate exports and backups independently. Do not upload datasets or weights to public issue reports.

## Verification

The development test creates three distinct synthetic recordings, rejects a changed dataset on resume, checks the two residual convolutions and output weights changed, verifies the prior checkpoint, and renders an unseen sentence. The active-job cancellation test verified the saved checkpoint bytes remained unchanged. Tests also cover duplicate, silent and clipped recordings and invalid authorization. The initial reference run measured validation loss 0.30181 before adaptation, 0.30075 after epoch 1 and 0.30068 after a resumed epoch. These are synthetic measurements on the reference Windows CPU. No private voice was used.
