using System;
using System.Numerics;

namespace JoltcSharp
{
    // ── Layer filter tables ──────────────────────────────────────────────────────
    public sealed class BroadPhaseLayerInterfaceTable : IDisposable
    {
        internal nint Handle;
        public BroadPhaseLayerInterfaceTable(uint numObjectLayers, uint numBroadPhaseLayers)
            => Handle = JoltNative.JPH_BroadPhaseLayerInterfaceTable_Create(numObjectLayers, numBroadPhaseLayers);
        public void MapObjectToBroadPhaseLayer(ObjectLayer objectLayer, BroadPhaseLayer broadPhaseLayer)
            => JoltNative.JPH_BroadPhaseLayerInterfaceTable_MapObjectToBroadPhaseLayer(Handle, objectLayer.Value, broadPhaseLayer.Value);
        public void Dispose() { if (Handle != 0) { JoltNative.JPH_BroadPhaseLayerInterface_Destroy(Handle); Handle = 0; } }
    }

    public sealed class ObjectLayerPairFilterTable : IDisposable
    {
        internal nint Handle;
        public ObjectLayerPairFilterTable(uint numObjectLayers)
            => Handle = JoltNative.JPH_ObjectLayerPairFilterTable_Create(numObjectLayers);
        public void EnableCollision(ObjectLayer a, ObjectLayer b)
            => JoltNative.JPH_ObjectLayerPairFilterTable_EnableCollision(Handle, a.Value, b.Value);
        public void Dispose() { if (Handle != 0) { JoltNative.JPH_ObjectLayerPairFilter_Destroy(Handle); Handle = 0; } }
    }

    public sealed class ObjectVsBroadPhaseLayerFilterTable : IDisposable
    {
        internal nint Handle;
        public ObjectVsBroadPhaseLayerFilterTable(BroadPhaseLayerInterfaceTable bp, uint numBroadPhaseLayers,
            ObjectLayerPairFilterTable obj, uint numObjectLayers)
            => Handle = JoltNative.JPH_ObjectVsBroadPhaseLayerFilterTable_Create(bp.Handle, numBroadPhaseLayers, obj.Handle, numObjectLayers);
        public void Dispose() { if (Handle != 0) { JoltNative.JPH_ObjectVsBroadPhaseLayerFilter_Destroy(Handle); Handle = 0; } }
    }

    // ── Shapes ───────────────────────────────────────────────────────────────────
    public class Shape : IDisposable
    {
        internal nint Handle;
        internal Shape(nint h) { Handle = h; }
        public void Dispose() { if (Handle != 0) { JoltNative.JPH_Shape_Destroy(Handle); Handle = 0; } }
    }

    public sealed class BoxShape : Shape
    {
        public BoxShape(Vector3 halfExtent, float convexRadius)
            : base(JoltNative.JPH_BoxShape_Create(in halfExtent, convexRadius)) { }
    }

    public sealed class CapsuleShape : Shape
    {
        public CapsuleShape(float halfHeightOfCylinder, float radius)
            : base(JoltNative.JPH_CapsuleShape_Create(halfHeightOfCylinder, radius)) { }
    }

    public sealed unsafe class StaticCompoundShapeSettings : IDisposable
    {
        internal nint Handle;
        public StaticCompoundShapeSettings() => Handle = JoltNative.JPH_StaticCompoundShapeSettings_Create();
        public void AddShape(Vector3 position, Quaternion rotation, Shape shape, uint userData)
            => JoltNative.JPH_CompoundShapeSettings_AddShape2(Handle, &position, &rotation, shape.Handle, userData);
        /// <summary>Bake into a StaticCompoundShape. Caller owns the returned Shape.</summary>
        public Shape Create() => new Shape(JoltNative.JPH_StaticCompoundShape_Create(Handle));
        public void Dispose() { if (Handle != 0) { JoltNative.JPH_ShapeSettings_Destroy(Handle); Handle = 0; } }
    }

    // ── Bodies ───────────────────────────────────────────────────────────────────
    public sealed unsafe class BodyCreationSettings : IDisposable
    {
        internal nint Handle;
        public BodyCreationSettings(Shape shape, Vector3 position, Quaternion rotation, MotionType motionType, ObjectLayer layer)
            => Handle = JoltNative.JPH_BodyCreationSettings_Create3(shape.Handle, &position, &rotation, motionType, layer.Value);
        public void Dispose() { if (Handle != 0) { JoltNative.JPH_BodyCreationSettings_Destroy(Handle); Handle = 0; } }
    }

    public readonly struct BodyInterface
    {
        internal readonly nint Handle;
        internal BodyInterface(nint h) { Handle = h; }
        /// <summary>Create + add a body. Disposes <paramref name="settings"/> (consumed).</summary>
        public BodyID CreateAndAddBody(BodyCreationSettings settings, Activation activation)
        {
            uint id = JoltNative.JPH_BodyInterface_CreateAndAddBody(Handle, settings.Handle, activation);
            settings.Dispose();
            return new BodyID(id);
        }
        public void RemoveAndDestroyBody(BodyID id) => JoltNative.JPH_BodyInterface_RemoveAndDestroyBody(Handle, id.Value);
    }

    // ── PhysicsSystem ────────────────────────────────────────────────────────────
    public sealed class PhysicsSystemSettings
    {
        public int MaxBodies = 10240;
        public int MaxBodyPairs = 65536;
        public int MaxContactConstraints = 10240;
        public int NumBodyMutexes = 0;
        public BroadPhaseLayerInterfaceTable BroadPhaseLayerInterface;
        public ObjectLayerPairFilterTable ObjectLayerPairFilter;
        public ObjectVsBroadPhaseLayerFilterTable ObjectVsBroadPhaseLayerFilter;
    }

    public sealed unsafe class PhysicsSystem : IDisposable
    {
        internal nint Handle;
        public PhysicsSystem(PhysicsSystemSettings s)
        {
            var n = new NativePhysicsSystemSettings
            {
                maxBodies = s.MaxBodies,
                numBodyMutexes = s.NumBodyMutexes,
                maxBodyPairs = s.MaxBodyPairs,
                maxContactConstraints = s.MaxContactConstraints,
                broadPhaseLayerInterface = s.BroadPhaseLayerInterface.Handle,
                objectLayerPairFilter = s.ObjectLayerPairFilter.Handle,
                objectVsBroadPhaseLayerFilter = s.ObjectVsBroadPhaseLayerFilter.Handle,
            };
            Handle = JoltNative.JPH_PhysicsSystem_Create(&n);
        }
        public BodyInterface BodyInterface => new BodyInterface(JoltNative.JPH_PhysicsSystem_GetBodyInterface(Handle));
        public Vector3 Gravity { set { JoltNative.JPH_PhysicsSystem_SetGravity(Handle, in value); } }
        public void OptimizeBroadPhase() => JoltNative.JPH_PhysicsSystem_OptimizeBroadPhase(Handle);
        public void Dispose() { if (Handle != 0) { JoltNative.JPH_PhysicsSystem_Destroy(Handle); Handle = 0; } }
    }

    // ── CharacterVirtual ─────────────────────────────────────────────────────────
    public sealed class CharacterVirtualSettings
    {
        public Shape Shape;
        public Vector3 Up = Vector3.UnitY;
        public float MaxSlopeAngle = (float)(46.0 * Math.PI / 180.0);
        public float Mass = 70f;
        public float MaxStrength = 100f;
        public float CharacterPadding = 0.02f;
        public float PenetrationRecoverySpeed = 1.0f;
        public float PredictiveContactDistance = 0.1f;
        public uint MaxNumHits = 256;
        public bool EnhancedInternalEdgeRemoval = false;
    }

    public sealed unsafe class CharacterVirtual : IDisposable
    {
        internal nint Handle;

        public CharacterVirtual(CharacterVirtualSettings settings, Vector3 position, Quaternion rotation, ulong userData, PhysicsSystem system)
        {
            var n = new JPH_CharacterVirtualSettings();
            JoltNative.JPH_CharacterVirtualSettings_Init(&n);   // native defaults first
            n.baseSettings.up = settings.Up;
            n.baseSettings.maxSlopeAngle = settings.MaxSlopeAngle;
            n.baseSettings.enhancedInternalEdgeRemoval = settings.EnhancedInternalEdgeRemoval;
            n.baseSettings.shape = settings.Shape != null ? settings.Shape.Handle : 0;
            n.mass = settings.Mass;
            n.maxStrength = settings.MaxStrength;
            n.characterPadding = settings.CharacterPadding;
            n.penetrationRecoverySpeed = settings.PenetrationRecoverySpeed;
            n.predictiveContactDistance = settings.PredictiveContactDistance;
            n.maxNumHits = settings.MaxNumHits;
            Handle = JoltNative.JPH_CharacterVirtual_Create(&n, in position, in rotation, userData, system.Handle);
        }

        public Vector3 Up
        {
            get { JoltNative.JPH_CharacterBase_GetUp(Handle, out var v); return v; }
            set { JoltNative.JPH_CharacterBase_SetUp(Handle, in value); }
        }
        public Vector3 Position
        {
            get { JoltNative.JPH_CharacterVirtual_GetPosition(Handle, out var v); return v; }
            set { JoltNative.JPH_CharacterVirtual_SetPosition(Handle, in value); }
        }
        public Vector3 LinearVelocity
        {
            get { JoltNative.JPH_CharacterVirtual_GetLinearVelocity(Handle, out var v); return v; }
            set { JoltNative.JPH_CharacterVirtual_SetLinearVelocity(Handle, in value); }
        }
        public GroundState GroundState => JoltNative.JPH_CharacterBase_GetGroundState(Handle);
        public Vector3 GroundNormal { get { JoltNative.JPH_CharacterBase_GetGroundNormal(Handle, out var v); return v; } }
        public Vector3 GroundVelocity { get { JoltNative.JPH_CharacterBase_GetGroundVelocity(Handle, out var v); return v; } }

        public void RefreshContacts(ref ObjectLayer layer, PhysicsSystem system, nint bodyFilter, nint shapeFilter)
            => JoltNative.JPH_CharacterVirtual_RefreshContacts(Handle, layer.Value, system.Handle, bodyFilter, shapeFilter);

        public void ExtendedUpdate(float dt, ExtendedUpdateSettings settings, ref ObjectLayer layer, PhysicsSystem system, nint bodyFilter, nint shapeFilter)
            => JoltNative.JPH_CharacterVirtual_ExtendedUpdate(Handle, dt, &settings, layer.Value, system.Handle, bodyFilter, shapeFilter);

        public Vector3 CancelVelocityTowardsSteepSlopes(Vector3 desiredVelocity)
        {
            JoltNative.JPH_CharacterVirtual_CancelVelocityTowardsSteepSlopes(Handle, in desiredVelocity, out var result);
            return result;
        }

        public void Dispose() { if (Handle != 0) { JoltNative.JPH_CharacterBase_Destroy(Handle); Handle = 0; } }
    }
}
