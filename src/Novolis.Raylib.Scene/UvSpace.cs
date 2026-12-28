namespace Novolis.Raylib.Scene;

/// <summary>Texture coordinate origin for a part.</summary>
public enum UvSpace
{
    /// <summary>V grows downward, matching image rows and CAD look atlases.</summary>
    Image,

    /// <summary>V grows upward, matching typical screen and OpenGL UVs.</summary>
    Bottom,
}
