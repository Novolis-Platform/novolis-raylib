using System.Numerics;
using Novolis.Raylib.Scene;

namespace Novolis.Raylib.Scene.Unit;

public class SceneMoveTests
{
    [Test]
    public async Task Path_midpoint_is_halfway()
    {
        var path = new ScenePath([new Vector3(0, 0, 0), new Vector3(0, 0, 4)]);
        await Assert.That(path.Length).IsEqualTo(4);
        await Assert.That(path.AtDistance(2).Z).IsEqualTo(2);
    }

    [Test]
    public async Task Orbit_starts_on_plus_z_and_looks_at_the_target()
    {
        var target = new Vector3(1, 3, 2);
        var move = SceneMoves.Orbit(target, radius: 5, height: 2, seconds: 8, startDegrees: 0, sweepDegrees: 360);
        var camera = move.At(0);
        await Assert.That(camera.Target).IsEqualTo(target);
        await Assert.That(camera.Eye.X).IsEqualTo(target.X);
        await Assert.That(camera.Eye.Z).IsEqualTo(target.Z + 5);
        await Assert.That(camera.Eye.Y).IsEqualTo(2);
    }

    [Test]
    public async Task Flyby_ends_at_the_destination()
    {
        var from = new Vector3(0, 2, 8);
        var to = new Vector3(4, 2, 0);
        var look = new Vector3(0, 1, 0);
        var move = SceneMoves.Flyby(from, to, look, seconds: 4);
        var end = move.At(4);
        await Assert.That(end.Eye).IsEqualTo(to);
        await Assert.That(end.Target).IsEqualTo(look);
    }

    [Test]
    public async Task Walk_duration_follows_path_length_and_speed()
    {
        var move = SceneMoves.Walk([Vector3.Zero, new Vector3(0, 0, 5)], eyeHeight: 1.65f, speed: 1.25f);
        await Assert.That(move.DurationSeconds).IsEqualTo(4);
        var camera = move.At(0);
        await Assert.That(camera.Eye.Y).IsGreaterThan(1.6f);
        await Assert.That(camera.Target.Z).IsGreaterThan(camera.Eye.Z);
    }

    [Test]
    public async Task Standing_eyes_turn_toward_a_look_target()
    {
        var eye = new Vector3(0, 1.2f, 0);
        var helm = new Vector3(2, 1.1f, 3);
        var move = VirtualEyes.Stand(eye).LookAt(helm, dwellSeconds: 1, turnSeconds: 0.5f);
        await Assert.That(move.DurationSeconds).IsEqualTo(1.5f);
        var start = move.At(0);
        var held = move.At(1.5f);
        var toHelm = Vector3.Normalize(helm - eye);
        var heldLook = Vector3.Normalize(held.Target - held.Eye);
        await Assert.That(held.Eye).IsEqualTo(eye);
        await Assert.That(Vector3.Dot(heldLook, toHelm)).IsGreaterThan(0.999f);
        await Assert.That(Vector3.Dot(Vector3.Normalize(start.Target - start.Eye), toHelm)).IsLessThan(0.9f);
    }

    [Test]
    public async Task Walking_eyes_can_swivel_while_moving()
    {
        var panel = new Vector3(2, 1.4f, 2);
        var move = VirtualEyes.Walk([Vector3.Zero, new Vector3(0, 0, 4)], speed: 1)
            .LookAt(panel, dwellSeconds: 2, turnSeconds: 0.4f);
        var camera = move.At(2.4f);
        var look = Vector3.Normalize(camera.Target - camera.Eye);
        var toPanel = Vector3.Normalize(panel - camera.Eye);
        await Assert.That(camera.Eye.Z).IsGreaterThan(1.5f);
        await Assert.That(Vector3.Dot(look, toPanel)).IsGreaterThan(0.999f);
    }
}
