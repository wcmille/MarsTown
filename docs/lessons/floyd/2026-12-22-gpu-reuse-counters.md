# Prove GPU-side reuse through pure helpers and observable caches, not device events

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-a88e94b29c45efda2

MonoGame 3.8.6 never raises `GraphicsDevice.ResourceCreated`, so it cannot count effects or textures made per frame. Move the vertex building into a pure class that takes a draw callback and assert the same array instance and zero `GC.GetAllocatedBytesForCurrentThread` bytes after warm-up frames (build the input primitives outside the measured frame). For per-device caches, rewrite the source file between two frames of one kept renderer and check the second frame still shows the first decode.
