using UnityEngine;

namespace SmashBurger
{
    /// <summary>Identifies the food a rack holds and a breakout ball carries. Pickle is the launcher's knockdown ball.</summary>
    public enum IngredientKind { Meatball, Bacon, FriedEgg, Salmon, Bun, Pickle }

    public static class IngredientInfo
    {
        // One rack of each menu food, repeated across the shelf. Pickle is reserved for the launcher.
        private static readonly IngredientKind[] RackMenu =
            { IngredientKind.Meatball, IngredientKind.Bacon, IngredientKind.FriedEgg, IngredientKind.Salmon, IngredientKind.Bun };

        public static int orderableCount => RackMenu.Length;

        public static IngredientKind ForRackSlot(int slot)
        {
            return RackMenu[Mathf.Abs(slot) % RackMenu.Length];
        }

        public static string Name(IngredientKind kind)
        {
            switch (kind)
            {
                case IngredientKind.Meatball: return "Meatball";
                case IngredientKind.Bacon: return "Bacon";
                case IngredientKind.FriedEgg: return "Fried Egg";
                case IngredientKind.Salmon: return "Salmon";
                case IngredientKind.Bun: return "Bun";
                default: return "Pickle";
            }
        }

        /// <summary>All-caps wording for the playtest HUD, with the food's cooked name.</summary>
        public static string Label(IngredientKind kind, bool prepared)
        {
            if (!prepared)
            {
                switch (kind)
                {
                    case IngredientKind.Meatball: return "RAW MEATBALL";
                    case IngredientKind.Bacon: return "RAW BACON";
                    case IngredientKind.FriedEgg: return "RAW EGG";
                    case IngredientKind.Salmon: return "RAW SALMON";
                    case IngredientKind.Bun: return "DOUGH BUN";
                    default: return "PICKLE";
                }
            }
            switch (kind)
            {
                case IngredientKind.Meatball: return "COOKED MEATBALL";
                case IngredientKind.Bacon: return "CRISPY BACON";
                case IngredientKind.FriedEgg: return "FRIED EGG";
                case IngredientKind.Salmon: return "GRILLED SALMON";
                case IngredientKind.Bun: return "TOASTED BUN";
                default: return "PICKLE";
            }
        }

        /// <summary>Tint for trails, ring, HUD text and rack highlights; tuned to each sprite's palette.</summary>
        public static Color ColorFor(IngredientKind kind, FoodState state)
        {
            return ColorFor(kind, state == FoodState.Cooked);
        }

        public static Color ColorFor(IngredientKind kind, bool prepared)
        {
            switch (kind)
            {
                case IngredientKind.Meatball:
                    return prepared ? new Color32(168, 98, 60, 255) : new Color32(218, 134, 116, 255);
                case IngredientKind.Bacon:
                    return prepared ? new Color32(205, 90, 66, 255) : new Color32(238, 152, 158, 255);
                case IngredientKind.FriedEgg:
                    return prepared ? new Color32(246, 196, 78, 255) : new Color32(238, 226, 180, 255);
                case IngredientKind.Salmon:
                    return prepared ? new Color32(244, 168, 128, 255) : new Color32(232, 106, 70, 255);
                case IngredientKind.Bun:
                    return prepared ? new Color32(208, 152, 96, 255) : new Color32(226, 208, 172, 255);
                default:
                    return prepared ? new Color32(130, 190, 90, 255) : new Color32(109, 190, 69, 255);
            }
        }
    }
}
