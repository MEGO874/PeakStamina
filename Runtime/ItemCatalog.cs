using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PeakStamina
{
    internal sealed class ItemCatalog
    {
        public struct Pickup
        {
            public Option Category;
            public Item Loose;
            public FakeItem Static;
            public Luggage Case;
            public Vector3 Anchor;

            public bool Available
            {
                get
                {
                    if (Case) return !Case.IsOpen && Case.isActiveAndEnabled;
                    if (Static) return !Static.pickedUp && Static.gameObject.activeInHierarchy;
                    return Loose && Loose.itemState == ItemState.Ground && !Loose.consuming &&
                        !Loose.blockInteraction && Loose.gameObject.activeInHierarchy;
                }
            }
        }

        private const float RefreshSeconds = .5f;
        private const float SceneSearchSeconds = 3f;
        private const float CacheSeconds = 15f;
        private readonly FoodRules food = new FoodRules();
        private FakeItem[] stationary;
        private float nextRefresh, nextSceneSearch, resetCache;
        private Character owner;
        public readonly List<Pickup> Nearby = new List<Pickup>();

        public void Clear()
        {
            if (stationary == null && Nearby.Count == 0 && !owner) return;
            Nearby.Clear();
            owner = null;
            stationary = null;
            nextRefresh = nextSceneSearch = resetCache = 0;
            food.Clear();
        }

        public void Refresh(OverlaySettings settings, Character local, Vector3 origin, float now)
        {
            if (owner != local)
            {
                Clear();
                owner = local;
            }
            if (now < nextRefresh) return;
            nextRefresh = now + RefreshSeconds;
            Nearby.Clear();
            if (now >= resetCache)
            {
                resetCache = now + CacheSeconds;
                food.Clear();
            }
            if (settings[Option.Luggage]) AddLuggage(settings, origin);
            if (!settings[Option.Food] && !settings[Option.Backpacks]) return;
            AddLooseItems(settings, origin);
            AddStaticItems(settings, origin, now);
        }

        private void AddLuggage(OverlaySettings settings, Vector3 origin)
        {
            if (Luggage.ALL_LUGGAGE == null) return;
            foreach (var box in Luggage.ALL_LUGGAGE)
            {
                var pickup = new Pickup { Case = box, Category = Option.Luggage };
                if (!pickup.Available) continue;
                pickup.Anchor = box.transform.position;
                if (settings.InItemRange((pickup.Anchor - origin).sqrMagnitude)) Nearby.Add(pickup);
            }
        }

        private void AddLooseItems(OverlaySettings settings, Vector3 origin)
        {
            // PEAK suspends idle ground items, so ALL_ACTIVE_ITEMS misses stationary food.
            if (Item.ALL_ITEMS == null) return;
            foreach (var item in Item.ALL_ITEMS)
            {
                var pickup = new Pickup { Loose = item };
                if (!pickup.Available || !settings.InItemRange((item.transform.position - origin).sqrMagnitude)) continue;
                AddItem(settings, pickup, item);
            }
        }

        private void AddStaticItems(OverlaySettings settings, Vector3 origin, float now)
        {
            if (stationary == null || now >= nextSceneSearch)
            {
                stationary = Object.FindObjectsByType<FakeItem>(FindObjectsSortMode.None);
                nextSceneSearch = now + SceneSearchSeconds;
            }
            foreach (var proxy in stationary)
            {
                var pickup = new Pickup { Static = proxy };
                if (!pickup.Available || !proxy.realItemPrefab) continue;
                pickup.Anchor = proxy.Center();
                if (settings.InItemRange((pickup.Anchor - origin).sqrMagnitude))
                    AddItem(settings, pickup, proxy.realItemPrefab);
            }
        }

        private void AddItem(OverlaySettings settings, Pickup pickup, Item item)
        {
            bool pack = item is Backpack;
            pickup.Category = pack ? Option.Backpacks : Option.Food;
            if (settings[pickup.Category] && (pack || food.Edible(item))) Nearby.Add(pickup);
        }
    }
}
