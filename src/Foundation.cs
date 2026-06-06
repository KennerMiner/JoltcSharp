namespace JoltcSharp
{
    /// <summary>Process-wide Jolt init/shutdown. Call <see cref="Init"/> once before any
    /// Jolt object is created and <see cref="Shutdown"/> once at exit.</summary>
    public static class Foundation
    {
        /// <summary>Initialise native Jolt. <paramref name="doublePrecision"/> is accepted
        /// for API compatibility but ignored (this binding targets the float native build).
        /// Returns true on success.</summary>
        public static bool Init(bool doublePrecision = false) => JoltNative.JPH_Init();

        public static void Shutdown() => JoltNative.JPH_Shutdown();
    }
}
