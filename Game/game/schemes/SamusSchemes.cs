using Engine.Configuration;
using Engine.Core;
using Engine.Input;
using Game.Settings;
using Engine.Shared;

namespace Game.Schemes;

/// <summary>
/// This game's control schemes (#5088): its own CLASSIC and MODERN, for the player's buttons and for a touch screen,
/// and CUSTOM, for the player's buttons (#5680), and beside them the mods', as the engine keeps them (<see cref="InstalledSchemes"/>). The player's choice is the control
/// STYLE and the touch screen's SCHEME; play held to the cartridge's goes by CLASSIC whatever is chosen, and a mod's
/// scheme for the player's buttons is settled as Samus's own are (<see cref="SettledScheme"/>).
/// </summary>
public sealed class SamusSchemes : InstalledSchemes
{
    /// <summary>What every scheme goes by, what Samus is armed with among it (#5684); null until a session first asks for a scheme.</summary>
    private SharedControls? _shared;

    /// <summary>What a joined player's schemes go by, by her: each joined Samus has her own, with her own armament and
    /// held-together and toggled run, over the same buttons and configuration as the first player's. None until a
    /// joined player is first asked for.</summary>
    private readonly Dictionary<Samus, SharedControls> _sharedByPlayer = [];

    /// <summary>The schemes of joined players, by her and the style's name: kept from their first asking on.</summary>
    private readonly Dictionary<(Samus Who, string Style), SamusScheme> _schemesByPlayer = [];

    /// <summary>The game's own CLASSIC for a touch screen; null until it is first gone by.</summary>
    private ClassicTouchScheme? _classicTouch;

    /// <summary>The game's own MODERN for a touch screen, kept as it remembers what the stick asked for in the update before; null until it is first gone by.</summary>
    private ModernTouchScheme? _modernTouch;

    /// <summary>The game's own CLASSIC for the player's buttons; null until it is first asked for, and kept from then on.</summary>
    private ClassicScheme? _classic;

    /// <summary>The game's own MODERN for the player's buttons; null until it is first gone by, and kept from then on.</summary>
    private ModernScheme? _modern;

    /// <summary>The game's own CUSTOM; null until it is first gone by, and kept from then on.</summary>
    private CustomScheme? _custom;

    /// <summary>
    /// The scheme the player's buttons go by now: the one chosen, or CLASSIC where the chosen one's mod is not on, and while
    /// play is held to the cartridge's (<see cref="CartridgePlay.Holds"/>).
    /// </summary>
    /// <param name="session">The game, by the player's choice, its content and whether it is held to the cartridge's.</param>
    public override SamusScheme Play(GameSession session)
    {
        SharedControls shared = Shared(session);
        string chosen = CartridgePlay.Holds(session) ? ClassicScheme.Called : Chosen(session, SchemeFor.Physical);
        if (!IsOwn(chosen))
            return (SamusScheme)OfMod(session, chosen);
        LeaveMods(SchemeFor.Physical);
        return chosen switch
        {
            ModernScheme.Called => _modern ??= new ModernScheme(shared),
            CustomScheme.Called => _custom ??= Custom(session),
            _ => Classic(session),
        };
    }

    /// <summary>
    /// The scheme <paramref name="player"/> is played by in co-operative play: their own, settling their own inputs
    /// against their own situation and armed with their own selection, over the same buttons as the first player's.
    /// The first player's is <see cref="Play"/> exactly. A mod's style is the first player's alone where players are
    /// joined together: a joined player goes by their own CLASSIC there, the cartridge's.
    /// </summary>
    /// <param name="session">The game the player plays in.</param>
    /// <param name="player">The player to be played.</param>
    public SamusScheme PlayFor(GameSession session, Engine.Actors.Player player)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(player);
        if (player is not Samus samus || ReferenceEquals(player, session.Player))
            return Play(session);

        SharedControls shared = SharedFor(session, samus);
        string chosen = CartridgePlay.Holds(session) ? ClassicScheme.Called : Chosen(session, SchemeFor.Physical);
        string style = chosen is ModernScheme.Called or CustomScheme.Called ? chosen : ClassicScheme.Called;
        if (_schemesByPlayer.TryGetValue((samus, style), out SamusScheme? kept))
            return kept;
        SamusScheme made = style switch
        {
            ModernScheme.Called => new ModernScheme(shared),
            CustomScheme.Called => new CustomScheme(shared, () => Declared(session)),
            _ => new ClassicScheme(shared, session.Options),
        };
        _schemesByPlayer[(samus, style)] = made;
        return made;
    }

    /// <summary>What a joined player's schemes go by: her own armament, held-together and toggled run, over the
    /// session's configuration and buttons. It goes by her each time it is asked for, as the first player's does.</summary>
    /// <param name="session">The game, for the player's configuration and their buttons.</param>
    /// <param name="samus">The joined Samus it goes by.</param>
    private SharedControls SharedFor(GameSession session, Samus samus)
    {
        if (!_sharedByPlayer.TryGetValue(samus, out SharedControls? shared))
        {
            shared = new SharedControls(session.Configuration, session.Schemes.Mapping, () => Rules(session));
            _sharedByPlayer[samus] = shared;
        }

        if (session.RoomInPlay is not null && shared.Armed.Follow(samus))
            shared.Held.LetGo();
        return shared;
    }

    /// <summary>
    /// What every scheme goes by: the player's configuration and buttons, what Samus is armed with, what is held together, and the
    /// rules of the controls the mods that are on give. There is one for the session, and no scheme's own. It goes by the Samus in the
    /// room in play, found each time it is asked for: a new one is armed with nothing, and nothing is held together yet.
    /// </summary>
    /// <param name="session">The game, for the player's configuration and their buttons.</param>
    private SharedControls Shared(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _shared ??= new SharedControls(session.Configuration, session.Schemes.Mapping, () => Rules(session));
        if (session.RoomInPlay is not null && session.Player is Samus samus && _shared.Armed.Follow(samus))
            _shared.Held.LetGo();
        return _shared;
    }

    /// <summary>What Samus is armed with: what the HUD shows, and what a scene or a demo begins with.</summary>
    /// <param name="session">The game.</param>
    public Armament Armed(GameSession session) => Shared(session).Armed;

    /// <summary>What <paramref name="samus"/> is armed with: the first player's <see cref="Armed"/> or a joined
    /// player's own independent weapon selection over the shared inventory.</summary>
    /// <param name="session">The game.</param>
    /// <param name="samus">The player whose armed selection is asked.</param>
    public Armament ArmedFor(GameSession session, Samus samus)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(samus);
        return ReferenceEquals(samus, session.Player) ? Shared(session).Armed : SharedFor(session, samus).Armed;
    }

    /// <summary>What the player holds together, which something that clings to Samus counts her struggles by.</summary>
    /// <param name="session">The game.</param>
    public HeldTogether Held(GameSession session) => Shared(session).Held;

    /// <summary>CUSTOM, made for <paramref name="session"/>: first used, it is put on its own standard buttons, and not on those the player has on CLASSIC (#5680).</summary>
    /// <param name="session">The game, for the player's configuration and their buttons.</param>
    private CustomScheme Custom(GameSession session)
    {
        var custom = new CustomScheme(Shared(session), () => Declared(session));
        if (!session.Options.SchemeBindings.ContainsKey(CustomScheme.Called))
            session.Schemes.Mapping.Restore(custom);
        return custom;
    }

    /// <summary>CLASSIC, the game's own scheme on its own controls, made for <paramref name="session"/> with the player's configuration.</summary>
    /// <param name="session">The game, for the player's configuration and their buttons.</param>
    public ClassicScheme Classic(GameSession session)
    {
        SharedControls shared = Shared(session);
        return _classic ??= new ClassicScheme(shared, session.Options);
    }

    /// <summary>The scheme the touch screen goes by now: the one chosen, or MODERN where the chosen one's mod is not on, or is held back as play is held to the cartridge's.</summary>
    /// <param name="session">The game, by the player's choice, its content and whether it is held to the cartridge's.</param>
    public override TouchScheme Touch(GameSession session)
    {
        string chosen = Chosen(session, SchemeFor.Touch);
        if (!IsOwn(chosen) && !CartridgePlay.Holds(session))
            return TouchOfMod(session, chosen);
        LeaveMods(SchemeFor.Touch);
        return chosen == ClassicScheme.Called ? _classicTouch ??= new ClassicTouchScheme(Classic(session)) : _modernTouch ??= new ModernTouchScheme();
    }

    /// <inheritdoc/>
    protected override IReadOnlyList<(string Name, string Words)> Own(SchemeFor what) => what == SchemeFor.Physical
        ? [(ClassicScheme.Called, "menu_control_style_classic"), (ModernScheme.Called, "menu_control_style_modern"), (CustomScheme.Called, "menu_control_style_custom")]
        : [(ClassicScheme.Called, "menu_touch_scheme_classic"), (ModernScheme.Called, "menu_touch_scheme_modern")];

    /// <summary>The player's buttons fall to CLASSIC, and the touch screen to MODERN.</summary>
    /// <inheritdoc/>
    protected override string Default(SchemeFor what) => what == SchemeFor.Physical ? ClassicScheme.Called : ModernScheme.Called;

    /// <inheritdoc/>
    protected override string Written(GameSession session, SchemeFor what)
    {
        ArgumentNullException.ThrowIfNull(session);
        var settings = new PlayerSettings(session.Configuration);
        string named = what == SchemeFor.Physical ? settings.ControlStyle : settings.TouchScheme;
        return string.IsNullOrWhiteSpace(named) ? throw new InvalidDataException($"The setting of the scheme for {what} names no scheme.") : named;
    }

    /// <inheritdoc/>
    protected override void Write(GameSession session, SchemeFor what, string name)
    {
        ArgumentNullException.ThrowIfNull(session);
        var settings = new PlayerSettings(session.Configuration);
        if (what == SchemeFor.Physical)
            settings.ControlStyle = name;
        else
            settings.TouchScheme = name;
    }

    /// <inheritdoc/>
    protected override SchemeCode CodeOf(GameSession session, string file)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new SamusSchemeCode(session.Content, file, Intents(session), () => Armed(session).Selected);
    }

    /// <inheritdoc/>
    protected override ControlRuleCode RuleOf(GameSession session, string file, IReadOnlyList<GameAction> intents)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new SamusRuleCode(session.Content, file, intents, () => _shared?.Armed.Selected ?? "");
    }

    /// <inheritdoc/>
    protected override ControlScheme Played(GameSession session, ScriptedScheme scheme)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new SettledScheme(scheme, Shared(session));
    }
}
