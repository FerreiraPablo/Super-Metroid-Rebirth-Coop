using Engine.Actors;
using Engine.Core;
using Engine.Input;
using Engine.Shared;
using Engine.Tests;
using Game.Data;
using Godot;

namespace Game.Tests;

/// <summary>
/// Co-operative play on one machine: a second gamepad pressing Start joins a player who plays beside the first, on
/// the same arsenal with energy of their own, and one who dies while the first lives waits out their wait and
/// presses Start on their gamepad to come back. Played here device by device, as the game loop samples them.
/// </summary>
public sealed class CoopChecks
{
    /// <summary>The first player's controller, merged with the keys as slot 0's pad.</summary>
    private const int Pad0 = 3;

    /// <summary>The second player's controller.</summary>
    private const int Pad1 = 5;

    /// <summary>Play on an open floor, Samus standing, as <see cref="PlayedGameChecks"/> plays its harness checks.</summary>
    private static GlitchPlay OnAFloor()
    {
        var play = new GlitchPlay(GlitchRoom.Open("coop_floor", 64, 16, static (_, row) => row >= 14), PixelPosition.FromWhole(256, 176), Facing.Right, projectMods: [], tasSync: false);
        play.Steps(60);
        return play;
    }

    /// <summary>A sample of what a device did in one update: <paramref name="down"/> held, <paramref name="pressed"/> newly.</summary>
    /// <param name="down">The inputs down, by name.</param>
    /// <param name="pressed">The inputs newly pressed, by name.</param>
    private static InputSample Sample(IEnumerable<string> down, IEnumerable<string> pressed) =>
        new(new HashSet<string>(down), new HashSet<string>(pressed), [], Pointer.None, []);

    /// <summary>Plays one co-operative update: the keys and the first player's pad do nothing, the second player's pad does <paramref name="pad1"/>.</summary>
    /// <param name="play">The play being played.</param>
    /// <param name="pad1">What the second player's pad did.</param>
    private static void StepCoop(GlitchPlay play, InputSample pad1) =>
        play.Session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad0] = InputSample.None,
            [Pad1] = pad1,
        });

    /// <summary>Plays <paramref name="updates"/> co-operative updates with the second pad holding <paramref name="held"/>.</summary>
    /// <param name="play">The play being played.</param>
    /// <param name="updates">How many updates.</param>
    /// <param name="held">The inputs the second pad holds, by name.</param>
    private static void StepCoop(GlitchPlay play, int updates, params string[] held)
    {
        for (int update = 0; update < updates; update++)
            StepCoop(play, Sample(held, update == 0 ? held : []));
    }

    /// <summary>Presses Start on the second pad and plays the update it joins on.</summary>
    /// <param name="play">The play being played.</param>
    private static void JoinSecond(GlitchPlay play) =>
        StepCoop(play, Sample(["pause"], ["pause"]));

    /// <summary>Pressing Start on a second gamepad joins a player beside the first, who moves by their own pad alone
    /// over the same arsenal: what the first spends and gains is theirs, and their energy is their own.</summary>
    [Check]
    public void StartOnAnotherGamepadJoinsBesideTheFirst()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        Samus first = play.Samus;
        int firstAt = first.Position.X.Whole;

        JoinSecond(play);
        Expect.Equal(2, session.Players.Count, "a second player has joined");
        var second = (Samus)session.Players[1];
        Expect.True(play.Room.PlayersInRoom.Contains(second), "the second player is in the room");
        Expect.True(ReferenceEquals(first.Inventory, second.Inventory), "their arsenal is one");
        Expect.True(second.HasOwnEnergy, "the second player's energy is their own");
        Expect.Equal(second.EnergyCapacity, second.EnergyNow, "the second player joins at full energy");
        Expect.True(first.Colours.Tint(first.Colours.SuitOf("power")) != second.Colours.Tint(second.Colours.SuitOf("power")),
            "the second player's suit is turned to another hue than the first's");

        first.Inventory.SetCapacity(Amounts.Missiles, 50);
        first.Inventory.Add(Amounts.Missiles, 5);
        Expect.Equal(5, second.Inventory.Amount(Amounts.Missiles), "what the first gains is the second's");

        int secondAt = second.Position.X.Whole;
        StepCoop(play, 30, "right");
        Expect.True(second.Position.X.Whole > secondAt + 10, "the second player runs by their own pad");
        Expect.Equal(firstAt, first.Position.X.Whole, "the first player stands where they stood");
        Expect.True(session.Mode is PlayingMode, "joining did not pause the game");
    }

    /// <summary>Where the first player plays by the keys alone, Start in play on any controller joins that
    /// controller's player, the lowest-numbered pad included: no controller is the first player's merely for being
    /// first read, and its Start there pauses nothing.</summary>
    [Check]
    public void StartOnAnyPadInPlayJoinsWhenTheFirstPlayerUsesKeys()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;

        // Pad0 is the lowest-numbered controller here, and the first player has taken hold of no controller.
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad0] = Sample(["pause"], ["pause"]),
            [Pad1] = InputSample.None,
        });
        Expect.Equal(2, session.Players.Count, "the first pad joined as the second player");
        Expect.True(session.Mode is PlayingMode, "and its Start asked for no pause");
        var second = (Samus)session.Players[1];
        int at = second.Position.X.Whole;
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad0] = Sample(["right"], ["right"]),
            [Pad1] = InputSample.None,
        });
        StepCoop(play, 20);
        Expect.True(second.Position.X.Whole > at, "and that pad plays them, moving by their pad alone");
    }

    /// <summary>Three other controllers join in the order they press Start: each takes the next place, and plays as
    /// the player of that place by their own pad alone.</summary>
    [Check]
    public void OtherGamepadsJoinInTheOrderTheyPressStart()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;

        // Devices 9, 7 and 5 in that pressing order: places 1, 2 and 3 in that order.
        foreach (int device in new[] { 9, 7, 5 })
        {
            session.StepCoop(new Dictionary<int, InputSample>
            {
                [-1] = InputSample.None,
                [device] = Sample(["pause"], ["pause"]),
            });
        }

        Expect.Equal(4, session.Players.Count, "three controllers have joined the first player");

        int[] starts = [play.Samus.Position.X.Whole, (int)session.Players[1].Position.X.Whole, (int)session.Players[2].Position.X.Whole, (int)session.Players[3].Position.X.Whole];
        RunDevice(session, 9, "right", 20);
        Expect.True(session.Players[1].Position.X.Whole > starts[1], "the first to press plays as the second player");
        Expect.Equal(starts[2], (int)session.Players[2].Position.X.Whole, "the second to press has not moved");
        RunDevice(session, 7, "right", 20);
        Expect.True(session.Players[2].Position.X.Whole > starts[2], "the second to press plays as the third player");
        RunDevice(session, 5, "right", 20);
        Expect.True(session.Players[3].Position.X.Whole > starts[3], "the third to press plays as the fourth player");
        Expect.Equal(starts[0], play.Samus.Position.X.Whole, "the first player stood throughout");
    }

    /// <summary>Plays <paramref name="updates"/> co-operative updates with <paramref name="device"/> holding <paramref name="held"/>.</summary>
    /// <param name="session">The session being played.</param>
    /// <param name="device">Godot's number for the controller.</param>
    /// <param name="updates">How many updates.</param>
    /// <param name="held">The inputs it holds, by name.</param>
    private static void RunDevice(GameSession session, int device, string held, int updates)
    {
        for (int update = 0; update < updates; update++)
        {
            session.StepCoop(new Dictionary<int, InputSample>
            {
                [-1] = InputSample.None,
                [device] = Sample([held], update == 0 ? [held] : []),
            });
        }
    }

    /// <summary>The first controller to press anything in the menus takes hold of play as the first player's, the
    /// press seen by the menus on that same update; nothing a second controller presses there joins it; and a game
    /// begun, which begins the session's game again, keeps the pad the first player's, driving the menus and then
    /// play as the first player by their own pad alone.</summary>
    [Check]
    public void ThePadThatTakesHoldOfTheMenusPlaysAsPlayerOneThroughANewGame()
    {
        var probe = new MenuProbe();
        using var play = new ModPlaying(() => probe);
        GameSession session = play.Session;

        // Second pad presses first in the menus (device 9): it takes hold of play as the first player's.
        session.StepCoop(new Dictionary<int, InputSample> { [9] = Sample(["down"], ["down"]) });
        Expect.Equal(9, session.FirstPlayerPad, "the first pad to press in the menus is the first player's");
        Expect.True(probe.Last.IsHeld(GameAction.Down), "and its press is read on that same update");

        // Another pad's Start in the menus joins nothing, and does not take the first player's pad from them.
        session.StepCoop(new Dictionary<int, InputSample> { [7] = Sample(["pause"], ["pause"]) });
        Expect.Equal(9, session.FirstPlayerPad, "the first player's pad is kept");
        Expect.Equal(0, session.Players.Count, "and no player is joined in the menus");

        // A game begun begins the session's game again: the pad stays the first player's, and keeps driving the menus.
        session.BeginAgain();
        session.StepCoop(new Dictionary<int, InputSample> { [9] = Sample(["right"], ["right"]) });
        Expect.Equal(9, session.FirstPlayerPad, "the pad is still the first player's after a game is begun");
        Expect.True(probe.Last.IsHeld(GameAction.Right), "and the menus still take its input");
    }

    /// <summary>The first player's pad plays the first player in play: bound as theirs, its buttons drive Player 1
    /// and its Start pauses for them; another pad's Start still joins beside them.</summary>
    [Check]
    public void TheFirstPlayersPadPlaysPlayerOneInPlayAndAnotherPadJoins()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        session.FirstPlayerPad = Pad0;
        Samus first = play.Samus;
        int firstAt = first.Position.X.Whole;

        for (int update = 0; update < 20; update++)
        {
            session.StepCoop(new Dictionary<int, InputSample>
            {
                [-1] = InputSample.None,
                [Pad0] = Sample(["right"], update == 0 ? ["right"] : []),
                [Pad1] = InputSample.None,
            });
        }

        Expect.True(first.Position.X.Whole > firstAt + 5, "Player 1 runs by their own pad");
        Expect.Equal(1, session.Players.Count, "their running asked for no join or pause");

        JoinSecond(play);
        Expect.Equal(2, session.Players.Count, "another pad's Start joins a second player");
        Expect.True(session.Mode is PlayingMode, "and asks for no pause");
    }

    /// <summary>Changing room brings every joined player with the first: none is left in the room behind, and the
    /// joined arrive beside the first where the way in puts them.</summary>
    [Check]
    public void ChangingRoomCarriesEveryone()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;

        JoinSecond(play);
        var second = (Samus)session.Players[1];
        Engine.World.Room before = play.Room;

        var playing = (PlayingMode)session.Mode;
        playing.ChangeRoom(GlitchRoom.ScenePath, new Engine.World.RoomEntry("", PixelVelocity.Zero, Facing.Right)
        {
            At = PixelPosition.FromWhole(256, 176),
        });

        Expect.True(!ReferenceEquals(before, play.Room), "a new room is in play");
        Expect.True(play.Room.PlayersInRoom.Contains(second), "the second player came with the first");
        Expect.True(second.GetParent() == play.Room, "and stands in the new room, not the old");
        Expect.True(Math.Abs(second.Position.X.Whole - play.Samus.Position.X.Whole) <= 32, "beside the first where they arrived");
    }

    /// <summary>A player who dies while the first lives is gone from play, waits their ten seconds out, and pressing
    /// Start on their gamepad before then does nothing; after it, they come back beside the first at full energy.
    /// The first's energy is untouched by all of it.</summary>
    [Check]
    public void TheDeadWaitAndStartToComeBack()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];
        int firstEnergy = first.EnergyNow;

        second.SetOwnEnergy(0);
        StepCoop(play, 120);
        Expect.True(second.IsDeadWaiting, "the second player is dead waiting, while the first lives on");
        Expect.True(!second.Visible, "the second player is out of sight while they wait");
        Expect.Equal(firstEnergy, first.EnergyNow, "the first player's energy is their own throughout");

        JoinSecond(play);
        Expect.True(second.IsDeadWaiting, "Start before the wait is out brings no one back");
        Expect.True(session.Mode is PlayingMode, "and asks for no pause");

        second.DeadWaitingFor = Engine.World.Room.RespawnWaitUpdates;
        JoinSecond(play);
        Expect.True(!second.IsDeadWaiting && second.Visible, "Start after the wait brings them back");
        Expect.Equal(second.EnergyCapacity, second.EnergyNow, "at full energy");
        Expect.True(Math.Abs(second.Position.X.Whole - first.Position.X.Whole) <= 16, "beside the first player");
        Expect.True(session.Mode is PlayingMode, "and asks for no pause");
    }

    /// <summary>In Ceres Elevator, where an ambient sequence (<c>CeresShaft</c>) runs for the room's whole stay,
    /// pressing Start on another gamepad is held off only while Samus's arrival lowers her, and joins Player 2 as
    /// soon as she lands and play is hers.</summary>
    [Check]
    public void AnotherGamepadJoinsInCeresElevatorWithAmbientSequenceRunning()
    {
        using var play = new ModPlaying(() => new PlayingMode("rooms/ceres/ceres_elevator.room", "AtCeresElevator"));
        GameSession session = play.Session;
        var playing = (PlayingMode)session.Mode;

        // Press Start on Pad1 while CeresArrival is still lowering Samus: queued, not yet spawned.
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad1] = Sample(["pause"], ["pause"]),
        });
        Expect.True(playing.Room.PlayingSequence, "Ceres Elevator has ambient sequences running");
        Expect.Equal(1, session.Players.Count, "join waits while CeresArrival lowers Samus");

        // Advance until CeresArrival finishes (60 wait + ~30 descent updates): CeresShaft is still running,
        // yet Samus has landed and Player 2 joins immediately.
        for (int update = 0; update < 140; update++)
        {
            session.StepCoop(new Dictionary<int, InputSample>
            {
                [-1] = InputSample.None,
                [Pad1] = InputSample.None,
            });
        }

        Expect.True(playing.Room.PlayingSequence, "CeresShaft is still running as an ambient sequence");
        Expect.Equal(2, session.Players.Count, "Player 2 joined once Samus landed in Ceres Elevator");
        Expect.True(playing.Room.PlayersInRoom.Contains(session.Players[1]), "Player 2 is in Ceres Elevator");
    }

    /// <summary>Passing through a real door (<see cref="DoorTransitionMode"/>) scrolls and places every joined player
    /// alongside Player 1 in the destination room rather than stranding them off-screen at the pre-scroll load spot.</summary>
    [Check]
    public void DoorTransitionCarriesJoinedPlayersIntoTheNextRoom()
    {
        using var play = new ModPlaying(() => new PlayingMode("rooms/crateria/landing_site.room", "AtGunship"));
        GameSession session = play.Session;
        var playing = (PlayingMode)session.Mode;

        // Join Player 2 in Landing Site.
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad1] = Sample(["pause"], ["pause"]),
        });
        Expect.Equal(2, session.Players.Count, "Player 2 joined in Landing Site");
        var first = (Samus)session.Players[0];
        var second = (Samus)session.Players[1];

        // Enter a real door in Landing Site and step through the entire DoorTransitionMode.
        Door door = playing.Room.GetChildren().OfType<Door>().First();
        first.Position = PixelPosition.FromWhole((int)door.Area.Left, (int)door.Area.Top + 16);
        playing.Room.EnterExit(door);
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad1] = InputSample.None,
        });
        Expect.True(session.Mode is DoorTransitionMode, "real door transition started");

        for (int update = 0; update < 260 && session.Mode is not PlayingMode; update++)
        {
            session.StepCoop(new Dictionary<int, InputSample>
            {
                [-1] = InputSample.None,
                [Pad1] = InputSample.None,
            });
        }

        Expect.True(session.Mode is PlayingMode, "door transition finished back in play");
        Expect.True(playing.Room.PlayersInRoom.Contains(second), "Player 2 is in the destination room");
        Expect.True(second.Visible, "Player 2 is visible in the destination room");
        Expect.True(Math.Abs(second.Position.X.Whole - first.Position.X.Whole) <= 8
            && Math.Abs(second.Position.Y.Whole - first.Position.Y.Whole) <= 8,
            $"Player 2 arrived right beside Player 1 (P1={first.Position.X.Whole},{first.Position.Y.Whole}, P2={second.Position.X.Whole},{second.Position.Y.Whole})");
    }

    /// <summary>In Teleport camera mode, a joined player left off-screen is not warped on the first
    /// update, then automatically teleports to Player 1 after the short grace period.</summary>
    [Check]
    public void OffScreenPlayerTeleportsAfterShortGracePeriod()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        new Settings.PlayerSettings(session.Configuration).CoopCamera = CoopCameraMode.Teleport;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];

        // Put Player 2 well outside the right edge of the viewport.
        int farX = session.PlayView.Right + 120;
        second.Arrive(PixelPosition.FromWhole(farX, first.Position.Y.Whole), PixelVelocity.Zero, Facing.Right);

        // Halfway through the short grace period, Player 2 has not warped yet.
        StepCoop(play, Engine.World.Room.OffScreenTeleportGraceUpdates / 2);
        Expect.True(Math.Abs(second.Position.X.Whole - first.Position.X.Whole) > 64, "still within short grace period");

        // After the grace period finishes, Player 2 teleports to Player 1.
        StepCoop(play, Engine.World.Room.OffScreenTeleportGraceUpdates);
        Expect.True(Math.Abs(second.Position.X.Whole - first.Position.X.Whole) <= 16, "off-screen player teleported to Player 1");
    }

    /// <summary>Holding L + R and pressing Select on a joined controller teleports that player to Player 1 on demand,
    /// even while still on screen.</summary>
    [Check]
    public void WarpHotkeyTeleportsJoinedPlayerOnDemand()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];

        // Move Player 2 80 pixels away (still on screen).
        second.Arrive(PixelPosition.FromWhole(first.Position.X.Whole + 80, first.Position.Y.Whole), PixelVelocity.Zero, Facing.Right);
        StepCoop(play, Sample(["menu_page_left", "menu_page_right", "menu_other"], ["menu_other"]));
        Expect.True(Math.Abs(second.Position.X.Whole - first.Position.X.Whole) <= 4, "warp hotkey teleported Player 2 to Player 1");
    }

    /// <summary>In FitAll co-op camera mode, separating two living players zooms the room out to keep both in view.</summary>
    [Check]
    public void FitAllCameraZoomsOutToKeepBothPlayersInView()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        new Settings.PlayerSettings(session.Configuration).CoopCamera = CoopCameraMode.FitAll;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];
        second.Arrive(PixelPosition.FromWhole(first.Position.X.Whole + 300, first.Position.Y.Whole), PixelVelocity.Zero, Facing.Right);

        StepCoop(play, 25);
        Expect.True(play.Room.Scale.X < 0.95f && play.Room.Scale.X >= 0.5f,
            $"FitAll zoomed out to fit both players (Scale.X={play.Room.Scale.X})");
    }

    /// <summary>Tapping LT or RT (<c>coop_warp</c>) on a joined controller immediately teleports that player to Player 1.</summary>
    [Check]
    public void TriggerButtonWarpsJoinedPlayerOnDemand()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];
        second.Arrive(PixelPosition.FromWhole(first.Position.X.Whole + 90, first.Position.Y.Whole), PixelVelocity.Zero, Facing.Right);

        StepCoop(play, Sample([Actions.CoopWarp.Name], [Actions.CoopWarp.Name]));
        Expect.True(Math.Abs(second.Position.X.Whole - first.Position.X.Whole) <= 4, "LT/RT trigger warped Player 2 to Player 1");
    }

    /// <summary>Joined players switch weapons independently without changing Player 1's selection, while consuming
    /// from the shared ammunition pool.</summary>
    [Check]
    public void JoinedPlayersSwitchWeaponsIndependentlyOnSharedAmmo()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        Samus first = play.Samus;
        first.Inventory.SetCapacity(Amounts.Missiles, 20);
        first.Inventory.Add(Amounts.Missiles, 10);

        JoinSecond(play);
        var second = (Samus)session.Players[1];
        Schemes.SamusSchemes schemes = session.Service<Schemes.SamusSchemes>();

        // Player 2 presses ItemSelect to arm Missiles; Player 1 remains on beam.
        StepCoop(play, Sample([Actions.ItemSelect.Name], [Actions.ItemSelect.Name]));
        Expect.Equal("", schemes.ArmedFor(session, first).Selected, "Player 1 stays on beam");
        Expect.Equal(Amounts.Missiles, schemes.ArmedFor(session, second).Selected, "Player 2 armed Missiles independently");

        // Player 2 fires a Missile, consuming 1 from the shared pool.
        StepCoop(play, Sample([GameAction.Attack.Name], [GameAction.Attack.Name]));
        Expect.Equal(9, first.Inventory.Amount(Amounts.Missiles), "Player 2's Missile consumed from shared ammo");

        // Player 2 cancels back to beam independently.
        StepCoop(play, Sample([Actions.ItemCancel.Name], [Actions.ItemCancel.Name]));
        Expect.Equal("", schemes.ArmedFor(session, second).Selected, "Player 2 returned to beam");
    }

    /// <summary>Manual trigger warp works for every living player (including Player 1) in SplitScreen mode too.</summary>
    [Check]
    public void PlayerOneAndFollowersCanWarpInSplitScreenMode()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        session.FirstPlayerPad = Pad0;
        new Settings.PlayerSettings(session.Configuration).CoopCamera = CoopCameraMode.SplitScreen;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];
        second.Arrive(PixelPosition.FromWhole(first.Position.X.Whole + 320, first.Position.Y.Whole), PixelVelocity.Zero, Facing.Right);

        // Player 1 taps LT/RT to warp to Player 2 while in SplitScreen mode.
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad0] = Sample([Actions.CoopWarp.Name], [Actions.CoopWarp.Name]),
            [Pad1] = InputSample.None,
        });
        Expect.True(Math.Abs(first.Position.X.Whole - second.Position.X.Whole) <= 4, "Player 1 warped to Player 2 in SplitScreen mode");
    }

    /// <summary>When Player 1 dies while Player 2 is alive, play continues (no Game Over), Player 1 waits 10 seconds
    /// and presses Start to revive beside Player 2; Game Over triggers only when ALL players die.</summary>
    [Check]
    public void PlayerOneWaitsAndRevivesWhileAllyLivesAndPartyWipeEndsGame()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        session.FirstPlayerPad = Pad0;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];

        // Player 1 dies while Player 2 is still alive: NO Game Over!
        first.SetOwnEnergy(0);
        StepCoop(play, 120);
        Expect.True(session.Mode is PlayingMode, "play continues when Player 1 dies while Player 2 lives");
        Expect.True(first.IsDeadWaiting && !first.Visible, "Player 1 is dead waiting");
        Expect.True(ReferenceEquals(play.Room.ViewPlayer, second), "camera follows living Player 2");

        // Pressing Start on Player 1's pad before 10s does not revive yet.
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad0] = Sample(["pause"], ["pause"]),
            [Pad1] = InputSample.None,
        });
        Expect.True(first.IsDeadWaiting, "Player 1 cannot revive before 10 seconds");
        Expect.True(session.Mode is PlayingMode, "Start did not pause while dead waiting");

        // After 10 seconds, pressing Start revives Player 1 beside Player 2 at full energy.
        first.DeadWaitingFor = Engine.World.Room.RespawnWaitUpdates;
        session.StepCoop(new Dictionary<int, InputSample>
        {
            [-1] = InputSample.None,
            [Pad0] = Sample(["pause"], ["pause"]),
            [Pad1] = InputSample.None,
        });
        Expect.True(!first.IsDeadWaiting && first.Visible, "Player 1 revived after 10 seconds");
        Expect.Equal(first.EnergyCapacity, first.EnergyNow, "Player 1 revived at full energy");
        Expect.True(session.Mode is PlayingMode, "still in play");

        // Now kill Player 1, then kill Player 2 while Player 1 is dead waiting -> Party wipe triggers DeathMode!
        first.SetOwnEnergy(0);
        StepCoop(play, 120);
        Expect.True(session.Mode is PlayingMode && first.IsDeadWaiting, "still alive with Player 2");
        second.SetOwnEnergy(0);
        StepCoop(play, 10);
        Expect.True(session.Mode is not PlayingMode, "party wipe ends the game only when all players are dead");
    }

    /// <summary>Saving while Player 1 is dead-waiting never writes 0 energy, and loading a save that already had 0
    /// energy restores Player 1 to full energy instead of soft-locking in a save-room death loop.</summary>
    [Check]
    public void SavingWhilePlayerOneIsDeadAndLoadingZeroEnergySaveNeverSoftLocks()
    {
        using GlitchPlay play = OnAFloor();
        GameSession session = play.Session;
        Samus first = play.Samus;

        JoinSecond(play);
        var second = (Samus)session.Players[1];
        second.SetOwnEnergy(55);

        // Player 1 dies while Player 2 is alive; Player 2 saves the game.
        first.SetOwnEnergy(0);
        StepCoop(play, 120);
        Expect.True(first.IsDeadWaiting, "Player 1 is dead-waiting");

        SaveData captured = SaveData.Capture(session, GlitchRoom.ScenePath, "Start");
        Expect.True(captured.Amounts[Inventory.Energy] > 0, "captured save never writes 0 energy for Player 1");
        Expect.True(captured.PlayersEnergy is not null && captured.PlayersEnergy[0] > 0, "PlayersEnergy[0] is positive");
        Expect.Equal(55, captured.PlayersEnergy![1], "living Player 2's energy is preserved");

        // Simulate loading an already-broken save file where both Amounts["energy"] and PlayersEnergy[0] were 0.
        captured.Amounts[Inventory.Energy] = 0;
        captured.PlayersEnergy[0] = 0;
        session.BeginAgain();
        captured.ApplyTo(session);
        Expect.Equal(first.EnergyCapacity, session.Player.Inventory.Amount(Inventory.Energy),
            "loading a 0-energy save heals Player 1 to full capacity");
        Expect.True(session.PendingPlayerEnergies is not null && session.PendingPlayerEnergies[0] > 0,
            "PendingPlayerEnergies[0] is also sanitized");
    }

    /// <summary>FitAll is the default co-op camera mode, and split-screen layouts match 2P (left/right), 3P (2 top +
    /// 1 full-width bottom), and 4P (2x2 quadrants) with no overlapping panes.</summary>
    [Check]
    public void FitAllIsDefaultAndSplitScreenLayoutsCoverScreenCleanly()
    {
        using GlitchPlay play = OnAFloor();
        Expect.Equal(CoopCameraMode.FitAll, new Settings.PlayerSettings(play.Session.Configuration).CoopCamera, "FitAll is default");

        // 2 players: left / right halves.
        Rect2I[] two = CoopSplitView.ComputeLayout(2, 32, 426, 208);
        Expect.Equal(2, two.Length, "2 panes for 2 players");
        Expect.True(two[0].End.X < two[1].Position.X, "2P panes do not overlap horizontally");
        Expect.Equal(208, two[0].Size.Y, "2P left pane covers full height");
        Expect.Equal(208, two[1].Size.Y, "2P right pane covers full height");

        // 3 players: 2 on top (left / right), 1 full-width on bottom.
        Rect2I[] three = CoopSplitView.ComputeLayout(3, 32, 426, 208);
        Expect.Equal(3, three.Length, "3 panes for 3 players");
        Expect.True(three[0].End.X < three[1].Position.X, "3P top panes do not overlap");
        Expect.True(three[0].End.Y < three[2].Position.Y, "3P bottom pane sits below top panes");
        Expect.Equal(426, three[2].Size.X, "3P bottom pane covers full horizontal width");

        // 4 players: 2x2 quadrants.
        Rect2I[] four = CoopSplitView.ComputeLayout(4, 32, 426, 208);
        Expect.Equal(4, four.Length, "4 panes for 4 players");
        Expect.True(four[0].End.X < four[1].Position.X && four[2].End.X < four[3].Position.X, "4P columns do not overlap");
        Expect.True(four[0].End.Y < four[2].Position.Y && four[1].End.Y < four[3].Position.Y, "4P rows do not overlap");
    }
}

/// <summary>A mode before play's own, as the menus are, that keeps control and records the last update's input it was
/// given: to tell what a controller's press there is read as.</summary>
public partial class MenuProbe : GameMode
{
    /// <summary>The last update's input, as the game settled it for the first player.</summary>
    public GameInput Last { get; private set; } = GameInput.None;

    /// <inheritdoc/>
    public override GameMode Step(GameInput input)
    {
        Last = input;
        return this;
    }
}
