using Avalonia.Media;
using GorillasCave.Pixel;

namespace GorillasCave.Tests;

public class PixelSpriteTests
{
    private const string Tiny = """
        # a tiny test sprite
        palette:
        k #000000
        y #FFFF00
        pixels:
        k.y
        .y.
        """;

    [Fact]
    public void Parses_the_palette_and_rows()
    {
        var sprite = PixelSprite.Parse("tiny", Tiny);

        Assert.Equal(3, sprite.Width);
        Assert.Equal(2, sprite.Height);
        Assert.Equal(Colors.Black, sprite.Palette['k']);
    }

    [Fact]
    public void Dots_are_see_through()
    {
        var buffer = PixelSprite.Parse("tiny", Tiny).Render();

        Assert.True(buffer.IsClear(1, 0));
        Assert.False(buffer.IsClear(0, 0));
    }

    [Fact]
    public void Flipping_mirrors_left_and_right()
    {
        var buffer = PixelSprite.Parse("tiny", Tiny).Render(flipX: true);

        Assert.Equal(Color.Parse("#FFFF00"), buffer[0, 0]);
        Assert.Equal(Colors.Black, buffer[2, 0]);
    }

    [Fact]
    public void Recolor_swaps_one_palette_letter()
    {
        var recolor = PixelSprite.ParseRecolor("y=#3E7CC8");
        var buffer = PixelSprite.Parse("tiny", Tiny).Render(recolor);

        Assert.Equal(Color.Parse("#3E7CC8"), buffer[2, 0]);
    }

    [Fact]
    public void A_bad_palette_line_explains_itself()
    {
        var ex = Assert.Throws<FormatException>(() => PixelSprite.Parse("bad", "palette:\nkk #000000\npixels:\nk"));
        Assert.Contains("bad", ex.Message);
    }
}

public class BlockFontTests
{
    [Fact]
    public void Covers_every_letter_used_in_room_titles()
    {
        foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 !·")
            Assert.True(BlockFont.Supports(c), $"No glyph for '{c}'");
    }

    [Fact]
    public void Rendered_width_matches_the_measurement()
    {
        var buffer = BlockFont.Render("GORILLA", Colors.White);

        Assert.Equal(BlockFont.MeasureWidth("GORILLA"), buffer.Width);
    }
}
