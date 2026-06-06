# JoltcSharp

A **minimal, Unity-and-modern-.NET-compatible** C# binding over the native
[`joltc`](https://github.com/amerkoleci/JoltPhysicsSharp) C API of
[Jolt Physics](https://github.com/jrouwe/JoltPhysics).

## Why this exists

The excellent [JoltPhysicsSharp](https://github.com/amerkoleci/JoltPhysicsSharp) binding
targets **net9/net10 and uses `[LibraryImport]`** (the .NET 7+ source-generated marshaller).
That can't load in **Unity 6**, which runs on **Mono / .NET Standard 2.1** (Unity's CoreCLR
runtime doesn't arrive until ~Unity 6.8 in 2026). The existing Unity Jolt forks are either a
low-level Burst/struct binding with no `CharacterVirtual`, or stale (pre-Jolt-5.0, missing
the modern character-controller features).

JoltcSharp fills that gap by targeting **`netstandard2.1` with classic `[DllImport]`**, the
universal lowest common denominator. The **same single assembly** runs in:

- **Unity 6** — Mono editor *and* IL2CPP player
- **Modern .NET** — net8/9/10 headless servers, tools, tests
- **Any other .NET client**

One binding, everywhere. (`netstandard2.1` is consumable by every modern runtime, and
`[DllImport]` is the universal P/Invoke mechanism — unlike `[LibraryImport]`.)

## Status

**Early — covering the surface a kinematic `CharacterVirtual` controller needs first**
(see [PLAN.md](PLAN.md)), then expanding. The cross-target linchpin is proven:
`smoke/` is a net9 host that loads this netstandard2.1 binding and initialises native Jolt.

| Slice | State |
|---|---|
| Foundation (Init/Shutdown) | ✅ done + smoke-verified |
| Layers / PhysicsSystem / shapes / bodies | 🔜 in progress |
| CharacterVirtual + ExtendedUpdate (stairs/stick/edge-removal/slope) | 🔜 in progress |
| Contact callbacks (doors) | ⏳ later (needs `[UnmanagedFunctionPointer]` on netstandard2.1) |
| Full `joltc` coverage | ⏳ roadmap |

## Native binaries

The managed binding is universal; the native `joltc` (`libjoltc.dylib` / `joltc.dll` /
`libjoltc.so`) is per-platform, vendored from the
[`JoltPhysics.Native`](https://www.nuget.org/packages/JoltPhysics.Native) package under
`runtimes/<rid>/native/`. Default `DllImport` resolution finds it next to the consuming
assembly (headless: copied to output; Unity: a labelled native plugin in `Plugins/`).

## License

MIT (see [LICENSE](LICENSE)). Wraps Jolt Physics (MIT) and cribs signatures from
JoltPhysicsSharp (MIT).
