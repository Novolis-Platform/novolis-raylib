using System.Globalization;

namespace Novolis.Raylib.Loaders;

internal static class ObjFaceLine
{
    internal static void TryAddTriangles(string line, List<int> indices)
    {
        var faceParts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (faceParts.Length < 4)
            return;

        var cornerCount = faceParts.Length - 1;
        var vIndices = new int[cornerCount];
        for (var c = 0; c < cornerCount; c++)
            vIndices[c] = ParseVertexIndex(faceParts[c + 1]);

        ObjFaceTriangulator.AddCorners(vIndices, indices);
    }

    private static int ParseVertexIndex(string token)
    {
        var slash = token.IndexOf('/');
        var num = slash >= 0 ? token[..slash] : token;
        return int.Parse(num, CultureInfo.InvariantCulture) - 1;
    }
}