using Novolis.Math.Geometry;

namespace Novolis.Raylib.Loaders;

internal static class ObjHelper
{
    public static TriangleMesh ParseTriangleMesh(ReadOnlySpan<byte> bytes) =>
        ObjTriangleMeshParser.Parse(bytes);
}