using System.Numerics;
using System.Text;
using Novolis.Math.Geometry;

namespace Novolis.Raylib.Loaders;

internal static class ObjTriangleMeshParser
{
    internal static TriangleMesh Parse(ReadOnlySpan<byte> bytes)
    {
        var text = Encoding.UTF8.GetString(bytes);
        var vertices = new List<Vector3>();
        var indices = new List<int>();

        foreach (var rawLine in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            ObjLineParser.TryAppend(rawLine, vertices, indices);

        return new TriangleMesh(vertices, indices);
    }
}