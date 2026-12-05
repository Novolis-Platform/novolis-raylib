using System.Numerics;

namespace Novolis.Raylib.Loaders;

internal static class ObjLineParser
{
    internal static void TryAppend(string rawLine, List<Vector3> vertices, List<int> indices)
    {
        var line = rawLine.Trim();
        if (line.Length == 0 || line[0] == '#')
            return;

        if (line.StartsWith("v ", StringComparison.Ordinal))
        {
            ObjVertexLine.TryAdd(line, vertices);
            return;
        }

        if (line.StartsWith("f ", StringComparison.Ordinal))
            ObjFaceLine.TryAddTriangles(line, indices);
    }
}