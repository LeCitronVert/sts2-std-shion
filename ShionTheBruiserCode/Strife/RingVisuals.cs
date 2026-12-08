using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.addons.mega_text;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.sts2.Core.Nodes.TopBar;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Rings visuals (<see cref="Rings"/>):
/// <list type="bullet">
/// <item>A Rings counter next to the top bar's Gold (<see cref="RingTopBar"/>).</item>
/// <item>A yellow Rings gauge above the head, with the Rings the enemies' attacks would use up pulsing red (<see cref="RingGauge"/>).</item>
/// <item>A yellow segment from the left of the health bar shows how much damage the Rings can still absorb (full when
/// you have at least your Max HP in Rings).</item>
/// </list>
/// </summary>
public static class RingVisuals
{
    public static readonly string RingIconPath = "ui/ring.png".ImagePath();
    public static readonly string RingLockoutIconPath = "ui/ring_lockout.png".ImagePath();

    public static void RefreshHealthBar(NCreature node)
    {
        if (FindHealthBar(node) is { } bar) bar.RefreshValues();
    }

    private static NHealthBar? FindHealthBar(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is NHealthBar bar) return bar;
            if (FindHealthBar(child) is { } found) return found;
        }
        return null;
    }
}

/// <summary>
/// The local player's Rings in the top bar, right of the Gold: the Ring icon and the amount. Shown while they have Rings
/// in a fight, or hold Super Form (0 then). Polled, visual only.
/// </summary>
[HarmonyPatch(typeof(NTopBarGold), nameof(NTopBarGold.Initialize))]
public static class RingTopBar
{
    private const string NodeName = "DreamersRingsCounter";
    private const float PollInterval = 0.2f;

    [HarmonyPostfix]
    public static void Postfix(NTopBarGold __instance, Player player) =>
        Callable.From(() => Attach(__instance, player)).CallDeferred();

    private static void Attach(NTopBarGold gold, Player player)
    {
        if (!GodotObject.IsInstanceValid(gold) || gold.GetParent() is not { } parent) return;
        parent.GetNodeOrNull(NodeName)?.QueueFree();

        var goldLabel = gold.GetNodeOrNull<MegaLabel>("%GoldLabel");
        var goldIcon = FindIcon(gold);
        if (goldLabel == null) return;

        // Hoverable: what Rings do (like the gauge over the head)
        var box = new HBoxContainer { Name = NodeName, MouseFilter = Control.MouseFilterEnum.Stop };
        HookHoverTip(box, player);
        box.AddThemeConstantOverride("separation", 4);
        var icon = new TextureRect
        {
            Texture = ResourceLoader.Exists(RingVisuals.RingIconPath) ? GD.Load<Texture2D>(RingVisuals.RingIconPath) : null,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = goldIcon?.Size is { X: > 0 } size ? size : new Vector2(48, 48),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var label = (MegaLabel)goldLabel.Duplicate();
        label.UniqueNameInOwner = false;
        box.AddChild(icon);
        box.AddChild(label);

        parent.AddChild(box);
        if (parent is Container)
        {
            parent.MoveChild(box, gold.GetIndex() + 1);
        }
        else
        {
            box.Position = gold.Position + new Vector2(gold.Size.X + 12, 0);
            box.Size = new Vector2(0, gold.Size.Y);
        }

        var last = -1;
        void Poll()
        {
            if (!GodotObject.IsInstanceValid(box) || !GodotObject.IsInstanceValid(label)) return;
            var rings = CombatManager.Instance.IsInProgress ? Rings.Get(player.Creature) : 0;
            box.Visible = rings > 0 || SuperForm.Has(player);
            if (rings == last) return;
            last = rings;
            label.SetTextAutoSize($"{rings}");
        }

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += Poll;
        box.AddChild(timer);
        Poll();
    }

    /// <summary>
    /// The Rings hover tip under the counter: with the current amount while they have some, else the general one
    /// (Super Form at 0 Rings).
    /// </summary>
    private static void HookHoverTip(Control owner, Player player)
    {
        bool Leaving() => !GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree() || owner.IsQueuedForDeletion();

        owner.MouseEntered += () =>
        {
            if (Leaving()) return;
            var tip = player.Creature.GetPower<Rings>() is { } rings
                ? rings.CreateGaugeHoverTip()
                : new HoverTip(ModelDb.Power<Rings>(), ModelDb.Power<Rings>().Description.GetFormattedText(), true);
            NHoverTipSet.CreateAndShow(owner, tip)
                ?.SetGlobalPosition(owner.GlobalPosition + new Vector2(0f, owner.Size.Y + 12f));
        };
        owner.MouseExited += () =>
        {
            if (!Leaving()) NHoverTipSet.Remove(owner);
        };
        owner.TreeExiting += () => Callable.From(() => NHoverTipSet.Remove(owner)).CallDeferred();
    }

    private static TextureRect? FindIcon(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is TextureRect rect) return rect;
            if (FindIcon(child) is { } found) return found;
        }
        return null;
    }
}

/// <summary>The yellow Ring segment on the health bar of a creature whose Rings protect it.</summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
public static class RingHealthBarPatch
{
    private const string SegmentName = "StrifeRingsForeground";
    private const float MinWidth = 12f;
    private static readonly Color SegmentColor = new(1f, 0.85f, 0.1f, 0.9f);

    private static readonly AccessTools.FieldRef<NHealthBar, Creature> CreatureRef =
        AccessTools.FieldRefAccess<NHealthBar, Creature>("_creature");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> PoisonForegroundRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_poisonForeground");
    private static readonly Func<NHealthBar, float> MaxFgWidth =
        AccessTools.MethodDelegate<Func<NHealthBar, float>>(AccessTools.PropertyGetter(typeof(NHealthBar), "MaxFgWidth"));

    [HarmonyPostfix]
    public static void Postfix(NHealthBar __instance)
    {
        var creature = CreatureRef(__instance);
        var poison = PoisonForegroundRef(__instance);
        if (creature is null || poison is null || !GodotObject.IsInstanceValid(poison)) return;
        if (poison.GetParent() is not { } mask) return;

        var segment = mask.GetNodeOrNull<NinePatchRect>(SegmentName);
        var rings = Rings.IsProtecting(creature) ? Rings.Get(creature) : 0;
        if (rings <= 0 || creature.MaxHp <= 0)
        {
            if (segment != null) segment.Visible = false;
            return;
        }

        if (segment == null)
        {
            segment = (NinePatchRect)poison.Duplicate((int)(Node.DuplicateFlags.Groups | Node.DuplicateFlags.UseInstantiation));
            segment.Name = SegmentName;
            segment.UniqueNameInOwner = false;
            segment.SelfModulate = SegmentColor;
            segment.Modulate = Colors.White;
            segment.MouseFilter = Control.MouseFilterEnum.Ignore;
            segment.AnchorLeft = 0f;
            segment.AnchorRight = 1f;
            // Drawn last: on top of the HP segment
            mask.AddChild(segment);
        }

        var width = MaxFgWidth(__instance);
        var end = Math.Max(Math.Min((float)rings / creature.MaxHp, 1f) * width, MinWidth);
        segment.Visible = true;
        segment.OffsetLeft = 0f;
        segment.OffsetRight = end - width;
    }
}

/// <summary>
/// Super Form on a player's body: a Super Saiyan-like aura (a yellow glow and light, see <see cref="SuperFormGlow"/>,
/// plus the game's power-up VFX kept alive with only the base of its gold flames, see <see cref="SuperFormAura"/>) with yellow particles rising around them (scenes/fx/rising_particles.tscn, like
/// Lurking Intensity's) and rare blue electric sparks drawn in code (super_form_sparks.tscn) while they have Rings;
/// at 0 Rings, the aura, glow and particles go away, the sparks turn red and they sweat now and then.
/// Also keeps the Ring health bar segment and the local player's music up to date. Visual only.
/// </summary>
public sealed class SuperFormFx
{
    private static string FxScene(string name) => Path.Join(MainFile.ResPath, "scenes", "fx", name + ".tscn");

    private const float PollInterval = 0.2f;

    private static readonly Color BlueSparks = new(0.45f, 0.75f, 1f);
    private static readonly Color RedSparks = new(1f, 0.25f, 0.2f);
    private static readonly Color ParticleColor = new(1f, 0.85f, 0.15f);

    private readonly NCreature _node;
    private readonly Creature _creature;
    private readonly Rect2 _bounds;
    private readonly SuperFormAura _aura;
    private SuperFormGlow? _glow;
    private Node2D? _particles;
    private Node2D? _sparks;
    private Node2D? _sweat;

    private (bool Active, int Rings)? _last;

    private SuperFormFx(NCreature node)
    {
        _node = node;
        _creature = node.Entity;
        _bounds = new Rect2(node.Visuals.Bounds.Position, node.Visuals.Bounds.Size);
        _aura = new SuperFormAura(node, _bounds);
    }

    public static void Attach(NCreature node)
    {
        if (node.Entity is not { IsPlayer: true }) return;
        var fx = new SuperFormFx(node);
        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += fx.Poll;
        node.AddChild(timer);
        node.TreeExiting += () => fx._aura.SetActive(false, instant: true);
        fx.Poll();
    }

    private void Poll()
    {
        if (!GodotObject.IsInstanceValid(_node) || _creature.Player is not { } player) return;
        var active = SuperFormPower.IsProtecting(_creature);
        var rings = Rings.Get(_creature);
        var hasRings = rings > 0;

        // Every poll: the game refuses to spawn the flames while the creature isn't interactable, so it retries
        _aura.SetActive(active && hasRings);

        var state = (active, rings);
        if (_last == state) return;
        var wasActive = _last?.Active ?? false;
        var hadRings = (_last?.Rings ?? 0) > 0;
        _last = state;

        SetGlow(active && hasRings);
        SetParticles(active && hasRings);
        SetSparks(active, hasRings);
        SetSweat(active && !hasRings);
        RingVisuals.RefreshHealthBar(_node);

        if (LocalContext.IsMe(player) && (wasActive != active || hadRings != hasRings)) StrifeMusic.Refresh();
    }

    private void SetGlow(bool on)
    {
        if (_glow == null)
        {
            if (!on || !GodotObject.IsInstanceValid(_node.Visuals)) return;
            _glow = SuperFormGlow.Create(_node.Visuals, _bounds, _node.GetCanvasLayerNode()?.Layer ?? 0);
        }
        _glow.SetActive(on);
    }

    /// <summary>Yellow particles rising around the body, like Lurking Intensity's red ones.</summary>
    private void SetParticles(bool on)
    {
        if (_particles == null)
        {
            if (!on || !GodotObject.IsInstanceValid(_node.Visuals)) return;
            _particles = GD.Load<PackedScene>(FxScene("rising_particles")).Instantiate<Node2D>();
            _node.Visuals.AddChild(_particles);
            _particles.Call("set_color", ParticleColor);
            _particles.Call("set_area", _bounds);
        }
        if (GodotObject.IsInstanceValid(_particles)) _particles.Call("set_active", on);
    }

    /// <summary>Electric sparks drawn in code (scenes/fx/super_form_sparks.tscn).</summary>
    private void SetSparks(bool on, bool blue)
    {
        if (_sparks == null)
        {
            if (!on || !GodotObject.IsInstanceValid(_node.Visuals)) return;
            _sparks = GD.Load<PackedScene>(FxScene("super_form_sparks")).Instantiate<Node2D>();
            _node.Visuals.AddChild(_sparks);
            _sparks.Call("set_area", _bounds);
        }
        if (GodotObject.IsInstanceValid(_sparks)) _sparks.Call("set_sparks", on, blue ? BlueSparks : RedSparks);
    }

    private void SetSweat(bool on)
    {
        if (_sweat == null)
        {
            if (!on) return;
            _sweat = GD.Load<PackedScene>(FxScene("tears")).Instantiate<Node2D>();
            _node.Visuals.AddChild(_sweat);
            var head = ShionVfx.HeadTop(_bounds, true);
            var y = _bounds.Position.Y + _bounds.Size.Y * 0.18f;
            var gap = _bounds.Size.X * 0.14f;
            _sweat.Call("set_head", new Vector2(head.X - gap, y), new Vector2(head.X + gap, y));
            _sweat.Call("set_stacks", 1);
        }
        if (GodotObject.IsInstanceValid(_sweat)) _sweat.Call("set_active", on);
    }
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
public static class SuperFormFxPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCreature __instance)
    {
        if (__instance.Entity is not { IsPlayer: true } || __instance.Visuals == null) return;
        if (__instance.Visuals.IsNodeReady())
        {
            SuperFormFx.Attach(__instance);
            return;
        }
        __instance.Visuals.Connect(Node.SignalName.Ready, Callable.From(() => SuperFormFx.Attach(__instance)),
            (uint)GodotObject.ConnectFlags.OneShot);
    }
}

/// <summary>
/// The game's power-up VFX (NPowerUpVfx), spawned once and kept alive: the sparkles in front (its thin front beams hidden),
/// and the flame columns behind the body cut down to their base around the feet (faded out above it by a shader), recolored
/// gold. Its own script fades and frees it after 1 s, so its processing is turned off; we fade it in / out ourselves and
/// keep it on the creature if they move. <see cref="SuperFormGlow"/> adds the glow above.
/// Other colors can be given (the Red Emerald Challenge's red aura on enemies, <see cref="EmeraldChallengeFx"/>).
/// Visual only. Fragile on purpose: it depends on how that base game scene is built (vfx_power_up.tscn).
/// </summary>
public sealed class SuperFormAura(NCreature node, Rect2 bounds, Color? flameColor = null, Color? flameCoreColor = null)
{
    private const float FadeTime = 0.3f;
    private const int ViewportSize = 540;

    // Fractions of the body's height above the feet: flames fully visible below the first, gone above the second
    private const float FlameFullHeight = 0.08f;
    private const float FlameCutHeight = 0.38f;

    // The base game's flames are Color(1, 0.28, 0) / Color(1, 0.71, 0)
    private static readonly Color FlameColor = new(1f, 0.68f, 0.05f);
    private static readonly Color FlameCoreColor = new(1f, 0.93f, 0.45f);

    private static readonly AccessTools.FieldRef<NPowerUpVfx, Sprite2D> BackVfxRef =
        AccessTools.FieldRefAccess<NPowerUpVfx, Sprite2D>("_backVfx");

    private static Shader? _baseShader;

    /// <summary>Additive like the game's, with the sprite faded out above <c>cut</c> (UV y).</summary>
    private static Shader BaseShader => _baseShader ??= new Shader
    {
        Code = """
            shader_type canvas_item;
            render_mode blend_add;
            uniform float cut = 0.0;
            uniform float full = 1.0;
            void fragment() {
                COLOR.a *= smoothstep(cut, full, UV.y);
            }
            """,
    };

    private NPowerUpVfx? _vfx;
    private Sprite2D? _back;
    private Vector2 _backOffset;
    private Tween? _tween;
    private bool _following;
    private bool _on;

    public void SetActive(bool on, bool instant = false)
    {
        if (on && !IsAlive()) _on = false;
        if (on == _on) return;
        if (on && !Spawn()) return;
        _on = on;

        if (on) Fade(1f, null);
        else if (instant) Free();
        else Fade(0f, Free);
    }

    private bool IsAlive() => _vfx != null && GodotObject.IsInstanceValid(_vfx) && _back != null && GodotObject.IsInstanceValid(_back);

    private bool Spawn()
    {
        if (IsAlive()) return true;
        Free();
        if (!GodotObject.IsInstanceValid(node)) return false;
        try
        {
            if (NPowerUpVfx.CreateNormal(node.Entity) is not { } vfx) return false;
            // _Ready already ran (it's added right away) and moved its back sprite to the back VFX layer
            if (BackVfxRef(vfx) is not { } back || !GodotObject.IsInstanceValid(back))
            {
                vfx.QueueFree();
                return false;
            }
            vfx.SetProcess(false);
            // No thin vertical light beams in front of the body
            if (vfx.GetNodeOrNull<CanvasItem>("FrontVfx/beams_front") is { } beams) beams.Visible = false;
            _vfx = vfx;
            _back = back;
            _backOffset = back.GlobalPosition - vfx.GlobalPosition;
            CutToBase(back);
            SetAlpha(0f);
            Recolor(vfx, flameColor ?? FlameColor, flameCoreColor ?? FlameCoreColor);

            if (!_following)
            {
                _following = true;
                node.GetTree().ProcessFrame += Follow;
            }
            return true;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Super Form aura: {ex}");
            Free();
            return false;
        }
    }

    /// <summary>Only the base of the flame columns, around the feet. Relative to the sprite, so it holds when moving.</summary>
    private void CutToBase(Sprite2D back)
    {
        var visuals = node.Visuals.GetGlobalTransform();
        var feetY = (visuals * bounds.End).Y;
        var bodyHeight = bounds.Size.Y * visuals.Scale.Y;
        var height = ViewportSize * back.GlobalScale.Y;
        var top = back.GlobalPosition.Y - height / 2f;
        float ToUv(float y) => (y - top) / height;

        var material = new ShaderMaterial { Shader = BaseShader };
        material.SetShaderParameter("cut", ToUv(feetY - bodyHeight * FlameCutHeight));
        material.SetShaderParameter("full", ToUv(feetY - bodyHeight * FlameFullHeight));
        back.Material = material;
    }

    /// <summary>Gold flames (or the given colors), on a copy of the material (the base game's is shared with every power-up).</summary>
    private static void Recolor(Node root, Color flame, Color core)
    {
        if (root is MeshInstance3D { MaterialOverride: ShaderMaterial material } mesh)
        {
            var recolored = (ShaderMaterial)material.Duplicate();
            recolored.SetShaderParameter("ColorParameter", flame);
            recolored.SetShaderParameter("ColorParameter2", core);
            mesh.MaterialOverride = recolored;
        }
        foreach (var child in root.GetChildren()) Recolor(child, flame, core);
    }

    /// <summary>Stays on the creature (Frontliner, Full Nelson...).</summary>
    private void Follow()
    {
        if (!IsAlive() || !GodotObject.IsInstanceValid(node))
        {
            StopFollowing();
            return;
        }
        var position = node.VfxSpawnPosition;
        if (_vfx!.GlobalPosition == position) return;
        _vfx.GlobalPosition = position;
        _back!.GlobalPosition = position + _backOffset;
    }

    private void StopFollowing()
    {
        if (!_following) return;
        _following = false;
        if (GodotObject.IsInstanceValid(node) && node.IsInsideTree()) node.GetTree().ProcessFrame -= Follow;
    }

    private void Fade(float alpha, Action? then)
    {
        _tween?.Kill();
        if (!IsAlive()) return;
        _tween = _vfx!.CreateTween();
        _tween.TweenMethod(Callable.From<float>(SetAlpha), _vfx.Modulate.A, alpha, FadeTime);
        if (then != null) _tween.TweenCallback(Callable.From(then));
    }

    private void SetAlpha(float alpha)
    {
        if (!IsAlive()) return;
        _vfx!.Modulate = new Color(1f, 1f, 1f, alpha);
        _back!.Modulate = new Color(1f, 1f, 1f, alpha);
    }

    private void Free()
    {
        _tween?.Kill();
        _tween = null;
        StopFollowing();
        if (_vfx != null && GodotObject.IsInstanceValid(_vfx)) _vfx.QueueFree();
        if (_back != null && GodotObject.IsInstanceValid(_back)) _back.QueueFree();
        _vfx = null;
        _back = null;
        _on = false;
    }
}

/// <summary>
/// Super Form's yellow glow: a soft additive halo drawn behind the body, plus a yellow PointLight2D that lights the
/// character and what's around them. Child of the creature's visuals, so it follows them. Visual only.
/// </summary>
public sealed class SuperFormGlow
{
    private const float FadeTime = 0.3f;
    private const int TextureSize = 256;
    private const float LightEnergy = 0.55f;

    private static readonly Color HaloColor = new(1f, 0.82f, 0.2f);
    private static readonly Color LightColor = new(1f, 0.85f, 0.35f);

    private readonly Node2D _root;
    private readonly PointLight2D _light;
    private Tween? _tween;

    private SuperFormGlow(Node2D root, PointLight2D light)
    {
        _root = root;
        _light = light;
    }

    public static SuperFormGlow Create(Node visuals, Rect2 bounds, int canvasLayer, Color? haloColor = null, Color? lightColor = null)
    {
        var center = bounds.GetCenter() + new Vector2(0f, bounds.Size.Y * 0.05f);
        var root = new Node2D { Name = "SuperFormGlow", Visible = false, Modulate = new Color(1f, 1f, 1f, 0f) };

        var halo = new Sprite2D
        {
            Texture = Radial(haloColor ?? HaloColor, [0.55f, 0.3f, 0.1f, 0f]),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Position = center,
            Scale = new Vector2(bounds.Size.X * 1.7f, bounds.Size.Y * 1.35f) / TextureSize,
        };
        root.AddChild(halo);

        var light = new PointLight2D
        {
            Texture = Radial(Colors.White, [1f, 0.6f, 0.2f, 0f]),
            Color = lightColor ?? LightColor,
            Energy = 0f,
            BlendMode = Light2D.BlendModeEnum.Add,
            Position = center,
            TextureScale = Math.Max(bounds.Size.X, bounds.Size.Y) * 2f / TextureSize,
            RangeLayerMin = canvasLayer,
            RangeLayerMax = canvasLayer,
        };
        root.AddChild(light);

        visuals.AddChild(root);
        // Behind the body
        visuals.MoveChild(root, 0);
        return new SuperFormGlow(root, light);
    }

    /// <summary>Radial falloff: alphas at 0, 35%, 70% and 100% of the radius.</summary>
    private static GradientTexture2D Radial(Color color, float[] alphas) => new()
    {
        Width = TextureSize,
        Height = TextureSize,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(0.5f, 0f),
        Gradient = new Gradient
        {
            Offsets = [0f, 0.35f, 0.7f, 1f],
            Colors = alphas.Select(a => new Color(color, a)).ToArray(),
        },
    };

    public void SetActive(bool on)
    {
        if (!GodotObject.IsInstanceValid(_root)) return;
        _tween?.Kill();
        if (on) _root.Visible = true;
        _tween = _root.CreateTween().SetParallel();
        _tween.TweenProperty(_root, "modulate:a", on ? 1f : 0f, FadeTime);
        _tween.TweenProperty(_light, "energy", on ? LightEnergy : 0f, FadeTime);
        if (!on) _tween.Chain().TweenCallback(Callable.From(() => _root.Visible = false));
    }
}
