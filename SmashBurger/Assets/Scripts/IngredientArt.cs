using System.Collections.Generic;
using UnityEngine;

namespace SmashBurger
{
    /// <summary>
    /// Ingredient icons from the Ghostpixxells pixel food pack (Assets/Resources/Food, 32px sprites at PPU 32).
    /// The launcher's pickle stays procedural: it is a ball first and food second, and the drawn
    /// version reads better in fast motion.
    /// </summary>
    public static class IngredientArt
    {
        // Visible (non-transparent) content of each sprite in pixels, measured from the 32px sources.
        // Sprites are scaled so the visible food spans the requested diameter despite canvas padding.
        private static readonly Dictionary<IngredientKind, float> ContentPixels =
            new Dictionary<IngredientKind, float>
            {
                { IngredientKind.Meatball, 23f },
                { IngredientKind.Bacon, 23f },
                { IngredientKind.FriedEgg, 22f },
                { IngredientKind.Salmon, 22f },
                { IngredientKind.Bun, 23f },
            };

        private const float PlateVisibleDiameter = 0.36f;
        private const float PlateContentPixels = 31f;

        private static readonly Dictionary<IngredientKind, Sprite> sprites =
            new Dictionary<IngredientKind, Sprite>();

        public static GameObject Build(BurgerBreakout game, Transform parent, IngredientKind kind,
            float diameter, int order)
        {
            GameObject root = new GameObject(IngredientInfo.Name(kind) + " art");
            root.transform.SetParent(parent, false);

            if (kind == IngredientKind.Pickle)
            {
                BuildDrawnPickle(game, root.transform, diameter, order);
                return root;
            }

            Stamp(game, root.transform, "Sprite", FoodSprite(kind), Vector2.zero, diameter, ContentPixels[kind], order);
            return root;
        }

        /// <summary>Places one sprite sized so its visible content spans visibleDiameter world units.</summary>
        public static GameObject Stamp(BurgerBreakout game, Transform parent, string label, Sprite sprite,
            Vector2 position, float visibleDiameter, float contentPixels, int order)
        {
            if (sprite == null) return null;
            GameObject item = new GameObject(label);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            SpriteRenderer image = item.AddComponent<SpriteRenderer>();
            image.sprite = sprite;
            image.sharedMaterial = game.SpriteMaterial;
            image.sortingOrder = order;
            // PPU is 32, so a 32px sprite is one world unit at scale 1; scale up to cancel canvas padding.
            image.transform.localScale = Vector3.one * (visibleDiameter * 32f / contentPixels);
            return item;
        }

        public static GameObject BuildPlate(BurgerBreakout game, Transform parent, Vector2 position, int order)
        {
            return Stamp(game, parent, "Plate", PlateSprite(), position, PlateVisibleDiameter, PlateContentPixels, order);
        }

        public static Sprite PlateSprite()
        {
            return Load("Plate");
        }

        public static Sprite FoodSprite(IngredientKind kind)
        {
            if (kind == IngredientKind.Pickle) return null;
            if (sprites.TryGetValue(kind, out Sprite cached)) return cached;
            Sprite sprite = Load(kind.ToString());
            sprites[kind] = sprite;
            return sprite;
        }

        private static Sprite Load(string name)
        {
            Sprite sprite = Resources.Load<Sprite>("Food/" + name);
            if (sprite == null) Debug.LogWarning("IngredientArt: missing sprite Resources/Food/" + name + ".png");
            return sprite;
        }

        private static void BuildDrawnPickle(BurgerBreakout game, Transform parent, float diameter, int order)
        {
            Color body = new Color32(109, 190, 69, 255);
            Color bump = new Color32(160, 220, 110, 255);
            game.Shape("Pickle", parent, Vector2.zero, Vector2.one * diameter * 0.96f, body, true, order);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * Mathf.PI * 2f / 5f + 0.35f;
                Vector2 bumpPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * diameter * 0.29f;
                game.Shape("Detail", parent, bumpPosition, Vector2.one * diameter * 0.17f, bump, true, order + 1);
            }
            game.Shape("Pickle shine", parent, new Vector2(-diameter * 0.14f, diameter * 0.16f),
                new Vector2(diameter * 0.22f, diameter * 0.1f), new Color(1f, 1f, 1f, 0.3f), true, order + 2);
        }
    }
}
