using OpenIGI.Core.Graphics;
using OpenIGI.Game.Player;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>The remastered crosshair's motion and its size on the screen.</summary>
public sealed class HudCrosshairTests
{
    private static PlayerAimFeedback Aim(long shots = 0, int hits = 0, int kills = 0, bool enemy = false, float spread = 0.02f, bool head = false) =>
        new(CrosshairShape.Rifle, spread, enemy, shots, hits, kills, head, head);

    [Fact]
    public void Taking_a_weapon_in_hand_marks_nothing_and_starts_at_its_spread()
    {
        HudCrosshairState state = new();
        state.Update(Aim(shots: 40, hits: 9, kills: 3, spread: 0.03f), 1f, 0f);
        Assert.Equal(0f, state.Hit);
        Assert.Equal(0f, state.Kill);
        Assert.Equal(0.03f, state.Spread, 4);
    }

    /// <summary>
    /// A timed action hides the sight but not the tally: the frames between carry the real counts, and the sight coming back marks
    /// no kill of before. I.G.I. 2's display left those frames' aim empty, counts at nought, and the last kill flashed again.
    /// </summary>
    [Fact]
    public void Hiding_the_sight_for_an_action_marks_no_old_kill_when_it_returns()
    {
        HudCrosshairState state = new();
        state.Update(Aim(shots: 12, hits: 3, kills: 1), 0f, 0f);
        state.Update(Aim(shots: 12, hits: 3, kills: 1), 5f, 5f);
        state.Update(new PlayerAimFeedback(CrosshairShape.None, 0f, false, 12, 3, 1, false, false), 6f, 1f);
        state.Update(Aim(shots: 12, hits: 3, kills: 1), 9f, 3f);

        Assert.False(state.KillShowing);
        Assert.False(state.HitShowing);
    }

    [Fact]
    public void A_round_opens_it_and_it_settles_back()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        state.Update(Aim(shots: 1), 1f / 30f, 1f / 30f);
        float open = state.Spread;
        Assert.True(open > 0.02f + (HudCrosshairState.KickPerShot * 0.5f));
        for (int frame = 2; frame < 60; frame++)
        {
            state.Update(Aim(shots: 1), frame / 30f, 1f / 30f);
        }

        Assert.InRange(state.Spread, 0.02f - 1e-3f, 0.02f + 1e-3f);
    }

    [Fact]
    public void A_hit_marks_briefly_and_a_kill_holds_longer_with_the_head_noted()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        state.Update(Aim(hits: 1, head: true), 0.1f, 0.1f);
        Assert.Equal(1f, state.Hit);
        Assert.True(state.HitHead);
        state.Update(Aim(hits: 1), 0.1f + HudCrosshairState.HitSeconds, HudCrosshairState.HitSeconds);
        Assert.Equal(0f, state.Hit);

        state.Update(Aim(hits: 2, kills: 1), 1f, 0.1f);
        Assert.Equal(1f, state.Kill);
        state.Update(Aim(hits: 2, kills: 1), 1f + (HudCrosshairState.KillSeconds * 0.5f), 0.1f);
        Assert.InRange(state.Kill, 0.4f, 0.6f);
    }

    [Fact]
    public void A_kill_hides_the_hit_and_a_second_kill_punches_it_out_again()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        state.Update(Aim(hits: 1), 0.1f, 0.1f);
        Assert.True(state.HitShowing);
        state.Update(Aim(hits: 2, kills: 1), 0.2f, 0.1f);
        Assert.False(state.HitShowing);
        Assert.True(state.KillShowing);
        Assert.Equal(HudCrosshairState.KillHeldScale, state.KillScale);

        state.Update(Aim(hits: 3, kills: 2), 0.4f, 0.2f);
        Assert.Equal(HudCrosshairState.KillPunchScale, state.KillScale, 3);
        state.Update(Aim(hits: 3, kills: 2), 0.4f + (HudCrosshairState.KillSeconds * 0.5f), 0.1f);
        Assert.InRange(state.KillScale, HudCrosshairState.KillHeldScale, HudCrosshairState.KillPunchScale);
        state.Update(Aim(hits: 3, kills: 2), 0.4f + HudCrosshairState.KillSeconds, 0.1f);
        Assert.False(state.KillShowing);
    }

    [Fact]
    public void Over_an_enemy_it_turns_and_turns_back()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        for (int frame = 1; frame <= 30; frame++)
        {
            state.Update(Aim(enemy: true), frame / 30f, 1f / 30f);
        }

        Assert.True(state.Enemy > 0.95f);
        for (int frame = 31; frame <= 60; frame++)
        {
            state.Update(Aim(), frame / 30f, 1f / 30f);
        }

        Assert.True(state.Enemy < 0.05f);
    }

    [Theory]
    [InlineData(0, 255, 255, 255)] // White, the default.
    [InlineData(1, 80, 255, 120)] // Green.
    [InlineData(7, 80, 140, 255)] // Blue.
    [InlineData(8, 160, 160, 160)] // Grey.
    public void Each_preset_colour_is_the_colour_it_names(int index, byte red, byte green, byte blue)
    {
        Bgra32 colour = HudCrosshair.ColourAt(index);
        Assert.Equal(red, colour.R);
        Assert.Equal(green, colour.G);
        Assert.Equal(blue, colour.B);
    }

    [Fact]
    public void The_new_choices_leave_the_crosshair_as_it_was()
    {
        Assert.Equal("0", HudCVars.CrosshairColour.DefaultText);
        Assert.Equal("255", HudCVars.CrosshairRed.DefaultText);
        Assert.Equal("255", HudCVars.CrosshairGreen.DefaultText);
        Assert.Equal("255", HudCVars.CrosshairBlue.DefaultText);
        Assert.Equal("0", HudCVars.CrosshairDotOnly.DefaultText);
    }

    [Fact]
    public void Custom_colour_and_dot_only_come_from_their_variables()
    {
        string colour = HudCVars.CrosshairColour.ValueText;
        string red = HudCVars.CrosshairRed.ValueText;
        string green = HudCVars.CrosshairGreen.ValueText;
        string blue = HudCVars.CrosshairBlue.ValueText;
        string dotOnly = HudCVars.CrosshairDotOnly.ValueText;
        try
        {
            // A colour no preset names, and only a dot: the style must carry both.
            Assert.True(HudCVars.CrosshairColour.TrySetText("9", out _));
            Assert.True(HudCVars.CrosshairRed.TrySetText("32", out _));
            Assert.True(HudCVars.CrosshairGreen.TrySetText("64", out _));
            Assert.True(HudCVars.CrosshairBlue.TrySetText("128", out _));
            Assert.True(HudCVars.CrosshairDotOnly.TrySetText("1", out _));

            CrosshairStyle style = CrosshairStyle.Current;
            Assert.Equal((byte)32, style.Ink.R);
            Assert.Equal((byte)64, style.Ink.G);
            Assert.Equal((byte)128, style.Ink.B);
            Assert.True(style.DotOnly);

            // Back on a preset, the three channels are ignored.
            Assert.True(HudCVars.CrosshairColour.TrySetText("7", out _));
            Assert.Equal(HudCrosshair.ColourAt(7).R, CrosshairStyle.Current.Ink.R);
            Assert.Equal(HudCrosshair.ColourAt(7).G, CrosshairStyle.Current.Ink.G);
            Assert.Equal(HudCrosshair.ColourAt(7).B, CrosshairStyle.Current.Ink.B);
        }
        finally
        {
            HudCVars.CrosshairColour.TrySetText(colour, out _);
            HudCVars.CrosshairRed.TrySetText(red, out _);
            HudCVars.CrosshairGreen.TrySetText(green, out _);
            HudCVars.CrosshairBlue.TrySetText(blue, out _);
            HudCVars.CrosshairDotOnly.TrySetText(dotOnly, out _);
        }
    }

    [Theory]
    [InlineData(0.0, 1920, 1.0, 0.0)]
    [InlineData(0.02, 1920, 1.0, 19.2)]
    [InlineData(0.02, 3840, 1.0, 38.4)]
    [InlineData(0.02, 1920, 0.5, 38.4)]
    public void A_spread_lands_as_far_out_as_the_view_sees_it(double spread, int width, double tanX, double pixels)
    {
        HudFrame frame = new(width, width * 9 / 16, 1, 0f, false, 0f, 0f)
        {
            Projector = new HudProjector(default, default, default, default, (float)tanX, width, width * 9 / 16),
        };
        Assert.Equal(pixels, HudCrosshair.SpreadPixels((float)spread, frame), 0.2);
    }
}
