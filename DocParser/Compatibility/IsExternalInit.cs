#if NETSTANDARD2_0
namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// This class is required for C# 9.0 record types to work in .NET Standard 2.0 projects.
    /// </summary>
    internal static class IsExternalInit { }
}
#endif