// Assets/Scripts/AR/MarkerGenerator.cs
using UnityEngine;

public static class MarkerGenerator
{
    static readonly int[] QR =
    {
        0x1fc57f, 0x104141, 0x17545d,
        0x17415d, 0x174b5d, 0x104e41,
        0x1fd57f, 0x1400, 0x1df5c4,
        0xf0ea8, 0x1f42e3, 0xb0fb8,
        0x9d2e5, 0x1c46, 0x1fd513,
        0x105c47, 0x175d55, 0x1746aa,
        0x175eed, 0x1057ba, 0x1fd2ef
    };

    public static Texture2D Generate()
    {
        const int size = 1024;

        var texture = new Texture2D(
            size, size, TextureFormat.RGB24, false
        );

        var pixels = new Color32[size * size];

        Color32 paper = new Color32(246, 239, 218, 255);
        Color32 ink = new Color32(20, 20, 27, 255);
        Color32 red = new Color32(112, 28, 38, 255);
        Color32 gold = new Color32(167, 112, 43, 255);

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = paper;

        void Rect(int x, int y, int w, int h, Color32 color)
        {
            for (int py = Mathf.Max(0, y);
                 py < Mathf.Min(size, y + h); py++)
            {
                for (int px = Mathf.Max(0, x);
                     px < Mathf.Min(size, x + w); px++)
                {
                    pixels[py * size + px] = color;
                }
            }
        }

        void Circle(int cx, int cy, int radius, Color32 color)
        {
            for (int y = -radius; y <= radius; y++)
            {
                int width = Mathf.FloorToInt(
                    Mathf.Sqrt(radius * radius - y * y)
                );

                Rect(cx - width, cy + y, width * 2 + 1, 1, color);
            }
        }

        void Line(int ax, int ay, int bx, int by, int width, Color32 c)
        {
            int steps = Mathf.Max(
                Mathf.Abs(bx - ax),
                Mathf.Abs(by - ay)
            );

            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : (float)i / steps;

                int x = Mathf.RoundToInt(Mathf.Lerp(ax, bx, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(ay, by, t));

                Rect(x - width / 2, y - width / 2, width, width, c);
            }
        }

        Rect(16, 16, 992, 992, ink);
        Rect(30, 30, 964, 964, paper);

        var random = new System.Random(731809);

        for (int i = 0; i < 310; i++)
        {
            int x = random.Next(55, 970);
            int y = random.Next(55, 970);

            if (x > 198 && x < 826 && y > 198 && y < 826)
                continue;

            int r = random.Next(5, 29);

            Color32 c = i % 4 == 0 ? red :
                        i % 5 == 0 ? gold : ink;

            if (i % 3 == 0)
            {
                Circle(x, y, r, c);

                if (r > 11)
                    Circle(x, y, r / 2, paper);
            }
            else
            {
                Line(x - r, y - r, x + r, y + r, 5, c);
                Line(x + r, y - r, x - r, y + r, 4, c);

                Rect(x, y, r, r / 2 + 2, c);
            }
        }

        Circle(123, 890, 72, ink);
        Circle(123, 890, 58, gold);
        Circle(123, 890, 38, ink);
        Circle(123, 890, 19, paper);

        Rect(849, 840, 122, 128, red);
        Rect(866, 857, 88, 94, paper);

        Line(870, 860, 950, 948, 14, ink);
        Line(950, 860, 870, 948, 14, ink);

        Rect(222, 222, 580, 580, Color.white);

        const int module = 20;
        const int start = 302;

        for (int y = 0; y < 21; y++)
        {
            for (int x = 0; x < 21; x++)
            {
                bool black = (QR[y] & (1 << (20 - x))) != 0;

                if (black)
                {
                    Rect(
                        start + x * module,
                        start + (20 - y) * module,
                        module,
                        module,
                        Color.black
                    );
                }
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        return texture;
    }
}
