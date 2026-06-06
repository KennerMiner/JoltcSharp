# JoltcSharp — coverage plan & roadmap

The strategy: **cover the small surface a kinematic `CharacterVirtual` controller needs
NOW**, verified end-to-end against a real consumer's tests, then expand to fuller `joltc`
coverage over time. We crib exact signatures from
[JoltPhysicsSharp `JoltApi.cs`](https://github.com/amerkoleci/JoltPhysicsSharp) (MIT) and
mechanically convert `[LibraryImport]` → `[DllImport]` (the only change needed for
netstandard2.1 / Unity).

## Conversion rules (LibraryImport → DllImport)
- `[LibraryImport(Lib)] public static partial RET F(args);`
  → `[DllImport(Lib)] internal static extern RET F(args);` (drop `partial`, add `extern`).
- `bool` returns/params: keep `[MarshalAs(UnmanagedType.U1)]` (matches native `bool`/`Bool8`).
- `[StructLayout(LayoutKind.Sequential)]` settings structs: copy field-for-field, byte-exact
  (the #1 crash risk — verify each against the native struct + a smoke).
- Callbacks (`delegate* unmanaged<...>`): **not** usable on netstandard2.1 (CS8889). Use
  `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` delegates +
  `Marshal.GetFunctionPointerForDelegate`, keeping the delegate instance rooted.

## Target surface (the CharacterVirtual controller subset)

Driven by what SubGame's `SimHostJolt` (the real consumer) calls. When its headless tests
(`JoltWalkFlatTests`, `JoltWallSlideTests`) pass against JoltcSharp, the slice is correct.

- [x] **Foundation** — `JPH_Init`, `JPH_Shutdown`.
- [ ] **Layers** — `BroadPhaseLayerInterfaceTable`, `ObjectLayerPairFilterTable`,
      `ObjectVsBroadPhaseLayerFilterTable` (+ `ObjectLayer`/`BroadPhaseLayer` value types).
- [ ] **PhysicsSystem** — create/destroy from `PhysicsSystemSettings`, `GetBodyInterface`,
      `SetGravity`, `OptimizeBroadPhase`.
- [ ] **Shapes** — `BoxShape`, `CapsuleShape`, `StaticCompoundShapeSettings`(+`AddShape`,
      `Create`), `Shape` destroy.
- [ ] **Bodies** — `BodyCreationSettings`, `BodyInterface.CreateAndAddBody`,
      `RemoveAndDestroyBody`, `BodyID`; enums `MotionType`, `Activation`.
- [ ] **CharacterVirtual** — create/destroy; `CharacterVirtualSettings` (Shape, Up,
      MaxSlopeAngle, Mass, MaxStrength, CharacterPadding, PenetrationRecoverySpeed,
      PredictiveContactDistance, MaxNumHits, **EnhancedInternalEdgeRemoval**); `ExtendedUpdate`
      (+ `ExtendedUpdateSettings`), `RefreshContacts`, `CancelVelocityTowardsSteepSlopes`;
      get/set Position, Up, LinearVelocity; get GroundState/GroundNormal/GroundVelocity;
      enum `GroundState`.
- [ ] **Doors (later)** — `OnContactValidate` via `[UnmanagedFunctionPointer]` delegate.

## Native packaging
Vendor `joltc` per RID under `runtimes/<rid>/native/` from `JoltPhysics.Native` (currently
1.0.10). Ship: `osx` (universal), `win-x64`, `linux-x64` first; add `linux-arm64`
(ARM cloud servers), `win-arm64`, Android as needed. macOS native is universal (Intel+ARM).

## Full-conversion roadmap (future)
1. Generate the *complete* `[DllImport]` `JoltApi` from upstream `JoltApi.cs` via a scripted
   `[LibraryImport]`→`[DllImport]` transform + a struct-layout audit (the bulk; ~1200 fns).
2. Port the upstream wrapper classes (`Body`, `Shape` family, constraints, `PhysicsSystem`
   step, queries) so JoltcSharp is a full drop-in alternative to JoltPhysicsSharp for
   netstandard2.1 consumers.
3. CI building native `joltc` per platform (or track `JoltPhysics.Native`), determinism build
   flags optional (`JPH_CROSS_PLATFORM_DETERMINISTIC`) for consumers who want input-only
   replication. (SubGame does NOT need character determinism — that lives in its fluid core.)
4. Publish: NuGet (`netstandard2.1`) for .NET consumers + a UPM package / `.unitypackage`
   (DLL + per-platform natives + import settings) for Unity.

## Notes
- Determinism is **not** a goal for the character-controller use case (server-authoritative +
  client predict/reconcile). It's available upstream as a native build flag for those who want it.
- Keep the public API shape close to JoltPhysicsSharp where practical, so consumers can swap.
