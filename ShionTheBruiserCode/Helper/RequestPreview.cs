namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// What a Request does when it resolves, for display only: which Valkyrs come (<see cref="Kind"/>) and the icons of the
/// Request forecast (<see cref="Visuals.RequestForecast"/>).
/// </summary>
public enum RequestKind
{
    /// <summary>Red or Yellow fly above the enemies.</summary>
    Attack,
    /// <summary>Green or White appear behind the player.</summary>
    Block,
    /// <summary>Noire appears in front of the enemies.</summary>
    Debuff,
    /// <summary>Card draw, Energy, buffs: Violet or Blue appear behind the player.</summary>
    Support,
}

/// <summary>Intent-like icon of the forecast.</summary>
public enum RequestIcon
{
    Attack,
    Block,
    Debuff,
    Buff,
    Draw,
    Card,
}

/// <summary>
/// One icon of the forecast and its number (null: icon only). <see cref="Amount"/> is read when the forecast refreshes,
/// so it must be a pure read (no RNG, no state change).
/// </summary>
public sealed record RequestEntry(RequestIcon Icon, Func<int?> Amount, int Hits = 1)
{
    public static RequestEntry Damage(Func<int?> amount, int hits = 1) => new(RequestIcon.Attack, amount, hits);
    public static RequestEntry Block(Func<int?> amount) => new(RequestIcon.Block, amount);
    public static RequestEntry Debuff(Func<int?> amount) => new(RequestIcon.Debuff, amount);
    public static RequestEntry Buff(Func<int?> amount) => new(RequestIcon.Buff, amount);
    public static RequestEntry Draw(Func<int?> amount) => new(RequestIcon.Draw, amount);
    public static RequestEntry Card(Func<int?> amount) => new(RequestIcon.Card, amount);

    public static Func<int?> None => () => null;
    public static Func<int?> Fixed(decimal value) => () => (int)value;
}

public sealed record RequestPreview(RequestKind Kind, IReadOnlyList<RequestEntry> Entries)
{
    public static RequestPreview Of(RequestKind kind, params RequestEntry[] entries) => new(kind, entries);
}
