using System.Collections.Generic;
using UnityEngine;

namespace POVLab
{
    public enum TestPattern
    {
        Text,
        VerticalStripe,
        Checkerboard
    }

    /// <summary>Generates simple, readable source images for the MVP scene.</summary>
    public static class TestPatternGenerator
    {
        private static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
            ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
            ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
            [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" }
        };

        public static Texture2D Create(TestPattern pattern, int width, int height)
        {
            width = Mathf.Max(8, width);
            height = Mathf.Max(8, height);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color32[width * height];
            var black = new Color32(0, 0, 0, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = black;

            switch (pattern)
            {
                case TestPattern.VerticalStripe:
                    DrawStripe(pixels, width, height);
                    break;
                case TestPattern.Checkerboard:
                    DrawCheckerboard(pixels, width, height);
                    break;
                default:
                    DrawText(pixels, width, height, "POVLAB");
                    break;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        public static Texture2D CreateText(int width, int height, string text)
        {
            width = Mathf.Max(8, width);
            height = Mathf.Max(8, height);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color32[width * height];
            var black = new Color32(0, 0, 0, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = black;
            DrawText(pixels, width, height, text);
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static void DrawStripe(Color32[] pixels, int width, int height)
        {
            var white = new Color32(255, 255, 255, 255);
            int stripeWidth = Mathf.Max(1, width / 128);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < stripeWidth; x++)
                {
                    pixels[y * width + x] = white;
                }
            }
        }

        private static void DrawCheckerboard(Color32[] pixels, int width, int height)
        {
            var white = new Color32(230, 230, 230, 255);
            var dark = new Color32(35, 35, 35, 255);
            int cell = Mathf.Max(4, width / 32);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool on = ((x / cell) + (y / cell)) % 2 == 0;
                    pixels[y * width + x] = on ? white : dark;
                }
            }
        }

        private static void DrawText(Color32[] pixels, int width, int height, string text)
        {
            var white = new Color32(255, 255, 255, 255);
            const int glyphWidth = 5;
            const int glyphGap = 1;
            int textColumns = text.Length * (glyphWidth + glyphGap) - glyphGap;
            int scale = Mathf.Max(1, Mathf.Min(width / (textColumns + 2), height / 9));
            int textPixelWidth = textColumns * scale;
            int textPixelHeight = 7 * scale;
            int offsetX = (width - textPixelWidth) / 2;
            int offsetY = (height - textPixelHeight) / 2;

            for (int ci = 0; ci < text.Length; ci++)
            {
                char ch = char.ToUpperInvariant(text[ci]);
                if (!Glyphs.TryGetValue(ch, out var rows)) continue;
                int charX = offsetX + ci * (glyphWidth + glyphGap) * scale;
                for (int row = 0; row < 7; row++)
                {
                    string bits = rows[row];
                    for (int col = 0; col < glyphWidth; col++)
                    {
                        if (bits[col] != '1') continue;
                        int px0 = charX + col * scale;
                        int py0 = offsetY + (6 - row) * scale;
                        for (int dy = 0; dy < scale; dy++)
                        {
                            int y = py0 + dy;
                            if (y < 0 || y >= height) continue;
                            for (int dx = 0; dx < scale; dx++)
                            {
                                int x = px0 + dx;
                                if (x < 0 || x >= width) continue;
                                pixels[y * width + x] = white;
                            }
                        }
                    }
                }
            }
        }
    }
}
