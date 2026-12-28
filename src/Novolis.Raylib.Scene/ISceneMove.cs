namespace Novolis.Raylib.Scene;

/// <summary>Timed camera motion for still sequences and video.</summary>
public interface ISceneMove
{
    /// <summary>Length of the move in seconds.</summary>
    float DurationSeconds { get; }

    /// <summary>Camera pose at <paramref name="seconds"/> from the start of the move.</summary>
    SceneCamera At(float seconds);
}
