using System;
using System.Collections.Generic;

namespace PeakStamina
{
    internal sealed class FoodRules
    {
        private const Item.ItemTags FoodTags = Item.ItemTags.PackagedFood | Item.ItemTags.Berry |
            Item.ItemTags.Mushroom | Item.ItemTags.GourmandRequirement | Item.ItemTags.Bird;
        private readonly List<ItemActionBase> actions = new List<ItemActionBase>();
        private readonly Dictionary<Item, bool> results = new Dictionary<Item, bool>();

        public bool Edible(Item item)
        {
            if ((item.itemTags & FoodTags) != 0) return true;
            bool known;
            if (results.TryGetValue(item, out known)) return known;
            bool edible = HasFoodAction(item);
            results.Add(item, edible);
            return edible;
        }

        private bool HasFoodAction(Item item)
        {
            var feedback = item.GetComponent<ItemUseFeedback>();
            if (feedback && IsEating(feedback.useAnimation)) return true;
            item.GetComponentsInChildren(false, actions);
            foreach (var action in actions)
            {
                if (!action) continue;
                if (action is Action_RestoreHunger || action is Action_RandomMushroomEffect) return true;
                var animation = action as Action_PlayAnimation;
                if (animation && IsEating(animation.animationName)) return true;
                var status = action as Action_ModifyStatus;
                if (status && status.statusType == CharacterAfflictions.STATUSTYPE.Hunger && status.changeAmount < 0)
                    return true;
            }
            return false;
        }

        private static bool IsEating(string animation)
        {
            return string.Equals(animation, "Eat", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(animation, "PlayerEat", StringComparison.OrdinalIgnoreCase);
        }

        public void Clear()
        {
            results.Clear();
            actions.Clear();
        }
    }
}
