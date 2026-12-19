using UnityEngine;

namespace SpineApp
{
    public static class IconSpriteFactory
    {
        public static Sprite CreateCheckmark(string name)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = name + "_Texture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            Vector2 a = new Vector2(10f, 34f);
            Vector2 b = new Vector2(25f, 20f);
            Vector2 c = new Vector2(54f, 50f);
            const float halfThickness = 3.4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var point = new Vector2(x + 0.5f, y + 0.5f);
                    float distance = Mathf.Min(
                        DistanceToSegment(point, a, b),
                        DistanceToSegment(point, b, c));
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(halfThickness + 0.5f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= 0.0001f)
            {
                return Vector2.Distance(point, start);
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);
            Vector2 projection = start + segment * t;
            return Vector2.Distance(point, projection);
        }
    }
}
