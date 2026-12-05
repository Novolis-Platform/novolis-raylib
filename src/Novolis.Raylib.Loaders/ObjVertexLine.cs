using System.Globalization;
using System.Numerics;

namespace Novolis.Raylib.Loaders;

internal static class ObjVertexLine
{
    internal static void TryAdd(string line, List<Vector3> vertices)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
            return;
        vertices.Add(new Vector3(
            float.Parse(parts[1], CultureInfo.InvariantCulture),
            float.Parse(parts[2], CultureInfo.InvariantCulture),
            float.Parse(parts[3], CultureInfo.InvariantCulture)));
    }
}