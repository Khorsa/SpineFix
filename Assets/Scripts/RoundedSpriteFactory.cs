using UnityEngine;

namespace SpineApp
{
    public static class RoundedSpriteFactory
    {
        public static Sprite CreateRoundedRectangle(float radius, string name)
        {
            const int size = 128;
            radius = Mathf.Clamp(radius, 1f, size * 0.5f - 2f);

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = name + "_Texture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float centreX = x + 0.5f;
                    float centreY = y + 0.5f;
                    float qx = Mathf.Abs(centreX - half) - (half - radius);
                    float qy = Mathf.Abs(centreY - half) - (half - radius);
                    float outsideX = Mathf.Max(qx, 0f);
                    float outsideY = Mathf.Max(qy, 0f);
                    float distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY)
                                     + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            int border = Mathf.CeilToInt(radius) + 2;
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }
    }
}
