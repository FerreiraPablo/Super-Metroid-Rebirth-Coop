using Engine.Actors;
using Engine.Core;
using Engine.Shared;
using Engine.World;

namespace Game.Saves;

/// <summary>
/// Quick-save / quick-load room checkpoints (F5 / F9) and room-entry warp recovery (F8) for single-player and
/// co-op play. Uses a plain, AOT/trim-safe text envelope stored beside normal save slots in <c>quicksave.dat</c>
/// without modifying any save slot.
/// </summary>
public static class QuickState
{
    private const string QuickSaveFile = "quicksave.dat";

    private readonly record struct PlayerPose(int X, int Y, bool FacesRight, int Energy);

    private static string FilePathOf(GameSession session) =>
        Path.Combine(session.Saves.Folder, QuickSaveFile);

    /// <summary>Captures the current session state, room, and all players' exact positions and energies.</summary>
    public static bool QuickSave(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.ModeOver<PlayingMode>() is not { } play)
            return false;

        Room room = play.Room;
        string entryPoint = room.Entry?.EntryPoint ?? "";
        SaveData save = SaveData.Capture(session, room.Scene, entryPoint);
        List<PlayerPose> poses = [.. session.Players.Select(p => new PlayerPose(
            p.Position.X.Whole,
            p.Position.Y.Whole,
            p.Facing == Facing.Right,
            p.IsDeadWaiting || p.IsDying || p.EnergyNow <= 0 ? Math.Max(1, p.EnergyCapacity) : p.EnergyNow))];

        var sb = new System.Text.StringBuilder();
        sb.AppendLine(entryPoint);
        sb.AppendLine(poses.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (PlayerPose pose in poses)
            sb.AppendLine($"{pose.X},{pose.Y},{(pose.FacesRight ? 1 : 0)},{pose.Energy}");
        sb.Append(save.Serialize());

        Directory.CreateDirectory(session.Saves.Folder);
        string path = FilePathOf(session);
        string temp = path + ".tmp";
        File.WriteAllText(temp, sb.ToString());
        File.Move(temp, path, overwrite: true);

        Godot.GD.Print($"[quickstate] saved {room.Scene} @ {entryPoint} ({poses.Count} players)");
        return true;
    }

    /// <summary>Loads the last quick save, restores inventory/progress/energies, and places players at their saved positions.</summary>
    public static bool QuickLoad(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        string path = FilePathOf(session);
        if (!File.Exists(path))
        {
            Godot.GD.Print("[quickstate] no quick save found");
            return false;
        }

        string entryPoint;
        var poses = new List<PlayerPose>();
        string saveJson;
        try
        {
            using var reader = new StringReader(File.ReadAllText(path));
            entryPoint = reader.ReadLine() ?? "";
            if (!int.TryParse(reader.ReadLine(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int count) || count < 0)
            {
                Godot.GD.Print("[quickstate] quick save corrupt");
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                string? line = reader.ReadLine();
                if (line is null)
                    break;
                string[] parts = line.Split(',');
                if (parts.Length == 4
                    && int.TryParse(parts[0], out int x)
                    && int.TryParse(parts[1], out int y)
                    && int.TryParse(parts[2], out int right)
                    && int.TryParse(parts[3], out int energy))
                {
                    poses.Add(new PlayerPose(x, y, right != 0, energy));
                }
            }

            saveJson = reader.ReadToEnd();
        }
        catch
        {
            Godot.GD.Print("[quickstate] quick save corrupt");
            return false;
        }

        if (string.IsNullOrWhiteSpace(saveJson))
        {
            Godot.GD.Print("[quickstate] no quick save data");
            return false;
        }

        var save = new SaveData();
        save.Deserialize(saveJson);
        session.BeginAgain();
        save.ApplyTo(session);

        var playing = new PlayingMode(save.Room, entryPoint);
        session.Darkness.Restart(0, 0);
        session.SwitchMode(playing);

        // Restore each player's exact saved position, facing, and energy in the reloaded room.
        for (int i = 0; i < session.Players.Count && i < poses.Count; i++)
        {
            Player player = session.Players[i];
            PlayerPose pose = poses[i];
            if (player is Samus samus)
                samus.Grapple?.Release();
            player.Position = PixelPosition.FromWhole(pose.X, pose.Y);
            player.Facing = pose.FacesRight ? Facing.Right : Facing.Left;
            player.Velocity = PixelVelocity.Zero;
            player.SetEnergyNow(pose.Energy);
        }

        Godot.GD.Print($"[quickstate] loaded {save.Room} @ {entryPoint}");
        return true;
    }

    /// <summary>Warps all living players cleanly back to the current room's entry point without losing progress (softlock recovery).</summary>
    public static bool WarpToRoomEntry(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.ModeOver<PlayingMode>() is not { } play)
            return false;

        Room room = play.Room;
        foreach (Player player in session.Players)
        {
            if (player is Samus samus)
                samus.Grapple?.Release();
        }

        if (room.Entry is not { } entry)
            return false;

        session.Darkness.Restart(0, 0);
        if (!ReferenceEquals(session.Mode, play))
            session.SwitchMode(play);
        play.ChangeRoom(room.Scene, new RoomEntry(entry.EntryPoint, PixelVelocity.Zero, entry.Facing));
        Godot.GD.Print($"[quickstate] warped to entry {room.Scene} @ {entry.EntryPoint}");
        return true;
    }
}
