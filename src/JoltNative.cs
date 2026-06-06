using System.Numerics;
using System.Runtime.InteropServices;

namespace JoltcSharp
{
    // ── Value types & enums (mirror joltc; ObjectLayer = uint, BroadPhaseLayer = byte). ──
    public readonly struct ObjectLayer { public readonly uint Value; public ObjectLayer(uint v) { Value = v; } }
    public readonly struct BroadPhaseLayer { public readonly byte Value; public BroadPhaseLayer(byte v) { Value = v; } }
    public readonly struct BodyID { public readonly uint Value; public BodyID(uint v) { Value = v; } }

    public enum MotionType { Static = 0, Kinematic = 1, Dynamic = 2 }
    public enum Activation { Activate = 0, DontActivate = 1 }
    public enum GroundState { OnGround = 0, OnSteepGround = 1, NotSupported = 2, InAir = 3 }
    public enum BackFaceMode { IgnoreBackFaces = 0, CollideWithBackFaces = 1 }

    /// <summary>Step settings for <see cref="CharacterVirtual.ExtendedUpdate"/>. Sequential
    /// layout matches joltc's ExtendedUpdateSettings.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ExtendedUpdateSettings
    {
        public Vector3 StickToFloorStepDown;
        public Vector3 WalkStairsStepUp;
        public float WalkStairsMinStepForward;
        public float WalkStairsStepForwardTest;
        public float WalkStairsCosAngleForwardContact;
        public Vector3 WalkStairsStepDownExtra;
    }

    // ── Native struct layouts (passed by unsafe pointer — must be byte-exact). ──
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePhysicsSystemSettings
    {
        public int maxBodies;
        public int numBodyMutexes;
        public int maxBodyPairs;
        public int maxContactConstraints;
        public int _padding;
        public nint broadPhaseLayerInterface;
        public nint objectLayerPairFilter;
        public nint objectVsBroadPhaseLayerFilter;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct JPH_CharacterBaseSettings
    {
        public Vector3 up;
        public Plane supportingVolume;
        public float maxSlopeAngle;
        [MarshalAs(UnmanagedType.U1)] public bool enhancedInternalEdgeRemoval;
        public nint shape;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct JPH_CharacterVirtualSettings
    {
        public JPH_CharacterBaseSettings baseSettings;
        public uint ID;                       // CharacterID
        public float mass;
        public float maxStrength;
        public Vector3 shapeOffset;
        public BackFaceMode backFaceMode;
        public float predictiveContactDistance;
        public uint maxCollisionIterations;
        public uint maxConstraintIterations;
        public float minTimeRemaining;
        public float collisionTolerance;
        public float characterPadding;
        public uint maxNumHits;
        public float hitReductionCosMaxAngle;
        public float penetrationRecoverySpeed;
        public nint innerBodyShape;
        public uint innerBodyIDOverride;      // BodyID
        public uint innerBodyLayer;           // ObjectLayer
    }

    /// <summary>Raw P/Invoke over native joltc. Classic [DllImport] only (netstandard2.1 /
    /// Unity-compatible). Signatures cribbed from amerkoleci/JoltPhysicsSharp JoltApi.cs (MIT)
    /// and converted from [LibraryImport]. Subset for a CharacterVirtual controller.</summary>
    internal static unsafe class JoltNative
    {
        internal const string Lib = "joltc";

        // Foundation
        [DllImport(Lib)] [return: MarshalAs(UnmanagedType.U1)] internal static extern bool JPH_Init();
        [DllImport(Lib)] internal static extern void JPH_Shutdown();

        // Layers
        [DllImport(Lib)] internal static extern nint JPH_BroadPhaseLayerInterfaceTable_Create(uint numObjectLayers, uint numBroadPhaseLayers);
        [DllImport(Lib)] internal static extern void JPH_BroadPhaseLayerInterfaceTable_MapObjectToBroadPhaseLayer(nint bpInterface, uint objectLayer, byte broadPhaseLayer);
        [DllImport(Lib)] internal static extern void JPH_BroadPhaseLayerInterface_Destroy(nint handle);
        [DllImport(Lib)] internal static extern nint JPH_ObjectLayerPairFilterTable_Create(uint numObjectLayers);
        [DllImport(Lib)] internal static extern void JPH_ObjectLayerPairFilterTable_EnableCollision(nint objectFilter, uint layer1, uint layer2);
        [DllImport(Lib)] internal static extern void JPH_ObjectLayerPairFilter_Destroy(nint handle);
        [DllImport(Lib)] internal static extern nint JPH_ObjectVsBroadPhaseLayerFilterTable_Create(nint broadPhaseLayerInterface, uint numBroadPhaseLayers, nint objectLayerPairFilter, uint numObjectLayers);
        [DllImport(Lib)] internal static extern void JPH_ObjectVsBroadPhaseLayerFilter_Destroy(nint handle);

        // PhysicsSystem
        [DllImport(Lib)] internal static extern nint JPH_PhysicsSystem_Create(NativePhysicsSystemSettings* settings);
        [DllImport(Lib)] internal static extern void JPH_PhysicsSystem_Destroy(nint handle);
        [DllImport(Lib)] internal static extern void JPH_PhysicsSystem_SetGravity(nint handle, in Vector3 gravity);
        [DllImport(Lib)] internal static extern void JPH_PhysicsSystem_OptimizeBroadPhase(nint handle);
        [DllImport(Lib)] internal static extern nint JPH_PhysicsSystem_GetBodyInterface(nint system);

        // Shapes
        [DllImport(Lib)] internal static extern nint JPH_BoxShape_Create(in Vector3 halfExtent, float convexRadius);
        [DllImport(Lib)] internal static extern nint JPH_CapsuleShape_Create(float halfHeightOfCylinder, float radius);
        [DllImport(Lib)] internal static extern void JPH_Shape_Destroy(nint shape);
        [DllImport(Lib)] internal static extern nint JPH_StaticCompoundShapeSettings_Create();
        [DllImport(Lib)] internal static extern void JPH_CompoundShapeSettings_AddShape2(nint handle, Vector3* position, Quaternion* rotation, nint shape, uint userData);
        [DllImport(Lib)] internal static extern nint JPH_StaticCompoundShape_Create(nint settings);
        [DllImport(Lib)] internal static extern void JPH_ShapeSettings_Destroy(nint settings);

        // Bodies
        [DllImport(Lib)] internal static extern nint JPH_BodyCreationSettings_Create3(nint shape, Vector3* position, Quaternion* rotation, MotionType motionType, uint objectLayer);
        [DllImport(Lib)] internal static extern void JPH_BodyCreationSettings_Destroy(nint settings);
        [DllImport(Lib)] internal static extern uint JPH_BodyInterface_CreateAndAddBody(nint handle, nint bodyCreationSettings, Activation activation);
        [DllImport(Lib)] internal static extern void JPH_BodyInterface_RemoveAndDestroyBody(nint handle, uint bodyID);

        // CharacterBase (shared by CharacterVirtual)
        [DllImport(Lib)] internal static extern void JPH_CharacterBase_Destroy(nint handle);
        [DllImport(Lib)] internal static extern void JPH_CharacterBase_GetUp(nint handle, out Vector3 result);
        [DllImport(Lib)] internal static extern void JPH_CharacterBase_SetUp(nint handle, in Vector3 value);
        [DllImport(Lib)] internal static extern GroundState JPH_CharacterBase_GetGroundState(nint handle);
        [DllImport(Lib)] internal static extern void JPH_CharacterBase_GetGroundNormal(nint handle, out Vector3 normal);
        [DllImport(Lib)] internal static extern void JPH_CharacterBase_GetGroundVelocity(nint handle, out Vector3 velocity);

        // CharacterVirtual
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtualSettings_Init(JPH_CharacterVirtualSettings* settings);
        [DllImport(Lib)] internal static extern nint JPH_CharacterVirtual_Create(JPH_CharacterVirtualSettings* settings, in Vector3 position, in Quaternion rotation, ulong userData, nint physicsSystem);
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtual_GetPosition(nint handle, out Vector3 position);
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtual_SetPosition(nint handle, in Vector3 position);
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtual_GetLinearVelocity(nint handle, out Vector3 velocity);
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtual_SetLinearVelocity(nint handle, in Vector3 velocity);
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtual_RefreshContacts(nint handle, uint layer, nint physicsSystem, nint bodyFilter, nint shapeFilter);
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtual_ExtendedUpdate(nint handle, float deltaTime, ExtendedUpdateSettings* settings, uint layer, nint physicsSystem, nint bodyFilter, nint shapeFilter);
        [DllImport(Lib)] internal static extern void JPH_CharacterVirtual_CancelVelocityTowardsSteepSlopes(nint handle, in Vector3 desiredVelocity, out Vector3 velocity);
    }
}
