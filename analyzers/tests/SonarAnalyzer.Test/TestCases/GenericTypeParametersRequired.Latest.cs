public class Unsafe
{
    public unsafe void Pointer<T>(T* value) where T : unmanaged { }                 // Compliant NET-5262
    public unsafe void PointerNotUsed<T, U>(T* value) where T : unmanaged { }       // Noncompliant NET-5262
    public unsafe void PointerToArray<T>(T*[] values) where T : unmanaged { }       // Compliant NET-5262
    public unsafe void FunctionPointerParameter<T>(delegate*<T, void> callback) { } // Compliant NET-5262
    public unsafe void FunctionPointerReturn<T>(delegate*<T> callback) { }          // Compliant NET-5262
    public unsafe void FunctionPointerNotUsed<T, U>(delegate*<T, void> callback) { } // Noncompliant NET-5262
}
