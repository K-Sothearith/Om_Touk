using UnityEngine;
using UnityEngine.UI;

namespace OmTouk.UI
{
    /// <summary>Original longboat silhouettes, woven trim, instrument marks, and contrast masks.</summary>
    [AddComponentMenu("")]
    public sealed class FestivalMark : Image
    {
        public enum Shape
        {
            Instrument = 1, Paddle, Weave, Coin, Speed, FadeLeft, FadeRight,
            CarvedButtonFace = 9, CarvedButtonTrim, StandingsScroll = 12, TimerScroll, LacquerPlaque, DragonRhythm
        }

        static readonly Sprite[] Sprites = new Sprite[(int)Shape.DragonRhythm + 1];

        [SerializeField] Shape design = Shape.Instrument;

        protected override void OnEnable()
        {
            base.OnEnable();
            SetDesign(design);
        }

        internal Shape Design => design;

        internal void SetDesign(Shape shape)
        {
            design = shape;
            int index = (int)shape;
            if (Sprites[index] == null)
            {
                Sprites[index] = shape >= Shape.CarvedButtonFace
                    ? Resources.Load<Sprite>($"KhmerUi/{shape}")
                    : MakeSprite(shape);
            }
            sprite = Sprites[index];
            type = Type.Simple;
        }

        static Sprite MakeSprite(Shape design)
        {
            const int width = 256, height = 96;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = $"Festival {design}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = (x + .5f) / width, v = (y + .5f) / height;
                float alpha;
                if (design >= Shape.FadeLeft)
                {
                    float t = design == Shape.FadeLeft ? 1f - u : u;
                    alpha = t * t * (3f - 2f * t);
                }
                else
                {
                    const float dx = .25f / width, dy = .25f / height;
                    alpha = .25f * (Inside(design, u - dx, v - dy) + Inside(design, u + dx, v - dy)
                                   + Inside(design, u - dx, v + dy) + Inside(design, u + dx, v + dy));
                }
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var image = Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.one * .5f,
                100f, 0, SpriteMeshType.FullRect);
            image.name = texture.name;
            image.hideFlags = HideFlags.HideAndDontSave;
            return image;
        }

        static int Inside(Shape design, float x, float y)
        {
            switch (design)
            {
                case Shape.Instrument:
                    return x >= .014f + .019f * y && x <= .963f + .037f * y ? 1 : 0;
                case Shape.Paddle:
                    bool shaft = y > .09f && y < .93f && Mathf.Abs(x - (.12f + y * .76f)) < .09f;
                    bool blade = Mathf.Abs(x - .78f) + Mathf.Abs(y - .78f) * .7f < .18f;
                    return shaft || blade ? 1 : 0;
                case Shape.Weave:
                    float diagonal = Mathf.Abs((x * 5f % 1f) - .5f) * 2f + Mathf.Abs(y - .5f) * 2f;
                    return diagonal < 1f && diagonal > .55f ? 1 : 0;
                case Shape.Coin:
                    float dx = x - .5f, dy = y - .5f;
                    float angle = Mathf.Atan2(dy, dx);
                    float radial = Mathf.Sqrt(dx * dx + dy * dy);
                    float rim = .46f - .016f * Mathf.Abs(Mathf.Sin(angle * 6f));
                    return (radial <= rim && radial >= .335f) || Mathf.Abs(dx) + Mathf.Abs(dy) < .215f ? 1 : 0;
                case Shape.Speed:
                    float streak = (x - y * .36f + .3f) * 3.4f;
                    return y > .2f && y < .8f && streak > .9f && streak < 3.7f && streak % 1f < .46f ? 1 : 0;
                default:
                    return 0;
            }
        }
    }
}
