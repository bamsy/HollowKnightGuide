using System;
using Modding;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>Everything the guide draws with. The pictures are made in code, so there are no image files.</summary>
    static class Textures
    {
        public static readonly Color Gold = new Color(1f, 0.83f, 0.36f);

        /// <summary>The game's title font, or null when it is not loaded.</summary>
        public static Font GameFont()
        {
            try
            {
                return CanvasUtil.TrajanBold;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static Sprite ToSprite(Texture2D texture)
        {
            var all = new Rect(0, 0, texture.width, texture.height);
            return Sprite.Create(texture, all, new Vector2(0.5f, 0.5f), 100f);
        }

        public static Texture2D Solid(Color color)
        {
            return Make(1, (x, y) => color);
        }

        /// <summary>A white dot with a dark outline.</summary>
        public static Texture2D Dot(int size)
        {
            var outline = new Color(0, 0, 0, 0.85f);
            return Make(
                size,
                (x, y) =>
                {
                    float radius = 2 * Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));
                    return radius < 0.68f ? Color.white
                        : radius < 0.95f ? outline
                        : Color.clear;
                }
            );
        }

        /// <summary>A white arrow with a dark outline. It points up.</summary>
        public static Texture2D Arrow(int size)
        {
            var outline = new Color(0.05f, 0.05f, 0.1f, 0.9f);
            return Make(
                size,
                (x, y) =>
                    IsInArrow(x, y, 0) ? Color.white
                    : IsInArrow(x, y, 0.045f) ? outline
                    : Color.clear
            );
        }

        static bool IsInArrow(float x, float y, float grow)
        {
            float fromMiddle = Mathf.Abs(x - 0.5f);
            bool head = y > 0.42f - grow && y < 0.95f + grow && fromMiddle < (0.95f + grow * 1.6f - y) * 0.75f;
            bool shaft = y > 0.06f - grow && y <= 0.45f && fromMiddle < 0.13f + grow;
            return head || shaft;
        }

        /// <summary>A square texture. The colour function gets each pixel's place from 0 to 1.</summary>
        static Texture2D Make(int size, Func<float, float, Color> colorAt)
        {
            var texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, colorAt((x + 0.5f) / size, (y + 0.5f) / size));
            texture.Apply();
            UnityEngine.Object.DontDestroyOnLoad(texture);
            return texture;
        }
    }
}
