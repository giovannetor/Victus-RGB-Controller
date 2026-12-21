# Animation safety review for 0.2

**Decision: mock previews only.** Physical static requests retain the 0.1 safeguards. Neither persistence nor a sustainable update rate has been established for the Victus 15-fa2xxx reference unit.

## Evidence and limits

- The owner confirmed 0.1 diagnostics and the two manual static colors. The separate seven-color experiment measured single-call latency with pauses. Neither test measured storage wear, queuing or sustained operation.
- Reflection-only reinspection of the [pinned assembly](TECHNICAL.md) confirmed that SetZoneColors requires four slots. On a successful read it reuses the buffer, changes bytes 25 through 36 as four consecutive RGB triples, then submits the buffer. A 5 ms sleep follows the read. The managed method exposes no volatile-only mode, commit policy or wear counter. The sleep is internal sequencing, not a frame interval.
- An independent [hp-wmi Linux patch proposal](https://lists.openwall.net/linux-kernel/2026/03/03/612) describes a firmware-managed 128-byte table with RGB starting at offset 25. This corroborates the layout. It cannot establish the storage medium, write coalescing or the implementation on this SKU.
- [HP Light Studio documentation](https://support.hp.com/gb-en/document/ish_9282184-5659745-16) describes effects and saved settings. It does not specify whether this keyboard uses the static method for effects or provide a lifetime or rate guarantee for that method.

A device could maintain RAM state, defer a persistent save, or commit each update. Even a power-cycle observation could reflect software restoring a saved profile. A color disappearing would not rule out an earlier persistent write. At one request per second for eight hours a day, the application would send 10,512,000 requests per year. This is hypothetical traffic, not a count of physical writes or an endurance estimate.

## Conditions for revisiting live mode

1. Obtain model and firmware specific evidence from HP or equivalent documented engineering evidence. Ask whether the table setter commits to nonvolatile storage, what triggers a save, whether there is a supported volatile animation interface, and what sustained rate, duty cycle and endurance limits apply.
2. Document evidence and derive a conservative budget including worst-case persistence. Without an explicit safe basis, stay mock-only. A successful short run cannot answer the endurance question.
3. Only after that review, obtain separate owner approval for a trial with explicit duration, total call cap, spacing and recovery plan. Require exclusive access, cancellation, no backlog or retries, and immediate stop on errors, unexpected latency or visible anomalies. Verify restoration and reassess after SDK or firmware changes.

No physical test, reboot, service change or raw device command is required for 0.2 previews.
