using System;
using System.Numerics;
using JoltcSharp;

// Staged bisect smoke for JoltcSharp — prints after each stage so a native crash localises
// the bad struct layout / signature.
internal static class Program
{
    static int Main()
    {
        Console.WriteLine("[1] Foundation.Init...");
        if (!Foundation.Init()) { Console.WriteLine("  FAIL init"); return 1; }
        Console.WriteLine("  ok");

        Console.WriteLine("[2] layers...");
        var bp = new BroadPhaseLayerInterfaceTable(2, 2);
        bp.MapObjectToBroadPhaseLayer(new ObjectLayer(0), new BroadPhaseLayer(0));
        bp.MapObjectToBroadPhaseLayer(new ObjectLayer(1), new BroadPhaseLayer(1));
        var opf = new ObjectLayerPairFilterTable(2);
        opf.EnableCollision(new ObjectLayer(0), new ObjectLayer(1));
        opf.EnableCollision(new ObjectLayer(0), new ObjectLayer(0));
        var ovb = new ObjectVsBroadPhaseLayerFilterTable(bp, 2, opf, 2);
        Console.WriteLine("  ok");

        Console.WriteLine("[3] PhysicsSystem...");
        var sys = new PhysicsSystem(new PhysicsSystemSettings
        {
            MaxBodies = 1024, MaxBodyPairs = 1024, MaxContactConstraints = 1024, NumBodyMutexes = 0,
            BroadPhaseLayerInterface = bp, ObjectLayerPairFilter = opf, ObjectVsBroadPhaseLayerFilter = ovb,
        });
        sys.Gravity = new Vector3(0, -9.81f, 0);
        Console.WriteLine("  ok");

        Console.WriteLine("[4] box shape + static body (deck)...");
        var deck = new BoxShape(new Vector3(4f, 0.25f, 4f), 0.02f);
        var bodies = sys.BodyInterface;
        var deckId = bodies.CreateAndAddBody(new BodyCreationSettings(
            deck, new Vector3(0, -0.25f, 0), Quaternion.Identity, MotionType.Static, new ObjectLayer(1)), Activation.DontActivate);
        sys.OptimizeBroadPhase();
        Console.WriteLine("  ok");

        Console.WriteLine("[5] capsule + CharacterVirtual...");
        var capsule = new CapsuleShape(0.3f, 0.2f);
        var ch = new CharacterVirtual(new CharacterVirtualSettings
        {
            Shape = capsule, Up = Vector3.UnitY, MaxSlopeAngle = 46f * MathF.PI / 180f,
            EnhancedInternalEdgeRemoval = true, MaxNumHits = 256, PenetrationRecoverySpeed = 1f,
        }, new Vector3(0, 0.5f, 0), Quaternion.Identity, 0, sys);
        Console.WriteLine($"  ok — pos={ch.Position} ground={ch.GroundState}");

        Console.WriteLine("[6] ExtendedUpdate x10 (walk +Z)...");
        var layer = new ObjectLayer(0);
        var ext = new ExtendedUpdateSettings
        {
            StickToFloorStepDown = new Vector3(0, -0.4f, 0), WalkStairsStepUp = new Vector3(0, 0.4f, 0),
            WalkStairsMinStepForward = 0.02f, WalkStairsStepForwardTest = 0.15f,
            WalkStairsCosAngleForwardContact = MathF.Cos(75f * MathF.PI / 180f), WalkStairsStepDownExtra = Vector3.Zero,
        };
        for (int i = 0; i < 10; i++)
        {
            ch.RefreshContacts(ref layer, sys, default, default);
            var v = new Vector3(0, 0, 2f);
            if (ch.GroundState == GroundState.OnGround) { float into = Vector3.Dot(v, Vector3.UnitY); if (into < 0) v -= Vector3.UnitY * into; }
            else v += new Vector3(0, -9.81f, 0) * (1f / 60f);
            v = ch.CancelVelocityTowardsSteepSlopes(v);
            ch.LinearVelocity = v;
            ch.ExtendedUpdate(1f / 60f, ext, ref layer, sys, default, default);
        }
        Console.WriteLine($"  ok — pos={ch.Position} ground={ch.GroundState}");

        Console.WriteLine("[7] dispose stages...");
        ch.Dispose(); Console.WriteLine("  ch ok");
        capsule.Dispose(); Console.WriteLine("  capsule ok");
        sys.Dispose(); Console.WriteLine("  sys ok (owns + freed the filter tables)");
        // NOTE: PhysicsSystem takes ownership of the filter tables — disposing them here
        // would double-free. They are released by sys.Dispose().
        Foundation.Shutdown(); Console.WriteLine("  shutdown ok");
        Console.WriteLine("[done] all stages passed.");
        return 0;
    }
}
