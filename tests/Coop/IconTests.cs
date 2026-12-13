using NUnit.Framework;

using Mods.BattletechUCU.Coop;

namespace Mods.BattletechUCU.Coop.Tests;

/// <summary>The owner's corner-button icons (2026-12-12: players and cog, upper right; their frames trimmed off, 20x20), baked in as RRGGBBAA rows.</summary>
public class IconTests
{
    /// <summary>20x20 (owner, 2026-12-12: "trimming off the brown exterior"), a solid white symbol.</summary>
    static void IsTrimmedIcon(string[] icon)
    {
        Assert.That(icon.Length, Is.EqualTo(20));
        foreach (string row in icon) Assert.That(row.Length, Is.EqualTo(20 * 8), row);
        int solid = 0;
        for (int y = 0; y < 20; y++)
            for (int x = 0; x < 20; x++)
                if (CoopRules.HexIconPixel(icon, x, y, out byte r, out byte g, out byte b, out byte a) && r == 255 && g == 255 && b == 255 && a > 0xC0) solid++;
        Assert.That(solid, Is.GreaterThan(30), "the symbol is there");
    }

    [Test] public void ThePlayersIconIsTheOwners() => IsTrimmedIcon(CoopRules.PlayersIcon);

    [Test] public void TheCogIsTheOwners() => IsTrimmedIcon(CoopRules.SettingsIcon);

    [Test] public void TheChatIconIsTheOwners() => IsTrimmedIcon(CoopRules.ChatIcon);

    [Test]
    public void AMalformedIconPixelIsTransparent()
    {
        Assert.That(CoopRules.HexIconPixel(null, 0, 0, out _, out _, out _, out _), Is.False);
        Assert.That(CoopRules.HexIconPixel(new[] { "FFFFFFFF" }, 1, 0, out _, out _, out _, out _), Is.False, "past the row");
        Assert.That(CoopRules.HexIconPixel(new[] { "FFFFFFFF" }, 0, 1, out _, out _, out _, out _), Is.False, "past the rows");
        Assert.That(CoopRules.HexIconPixel(new[] { "FFFFFF00" }, 0, 0, out _, out _, out _, out _), Is.False, "alpha 0");
        Assert.That(CoopRules.HexIconPixel(new[] { "FFFFFF80" }, 0, 0, out _, out _, out _, out byte a), Is.True);
        Assert.That(a, Is.EqualTo(0x80));
    }
}
