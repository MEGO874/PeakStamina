using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace PeakStamina
{
    internal static class ItemTests
    {
        public static void Run(string directory)
        {
            TestResources();
            TestMenu(directory);
            TestFood();
            TestPickupStates();
            TestProjection();
        }

        private static void TestResources()
        {
            var runtime = Assembly.ReflectionOnlyLoad(Storage.Resource("runtime"));
            foreach (var icon in new[] { IconArt.Burger, IconArt.Suitcase })
            {
                using (var embedded = runtime.GetManifestResourceStream(icon.Resource))
                using (var bytes = new MemoryStream())
                {
                    embedded.CopyTo(bytes);
                    Tests.Check(bytes.ToArray().SequenceEqual(icon.Read()), "preview and runtime share " + icon.Resource);
                }
                int height = icon.DrawHeight(28);
                int width = icon.DrawWidth(28);
                Tests.Check(Math.Max(height, width) == 28 && width > 10 && height > 10, "icon fit");
            }
        }

        private static void TestMenu(string directory)
        {
            string file = Path.Combine(directory, "items.ini");
            File.WriteAllText(file, "Markers=0\nWidth=3");
            var settings = new OverlaySettings();
            settings.Load(file);
            Tests.Check(settings.ShowItems && !settings[Option.Markers] && settings.Width == 3, "upgrade from v2.0 profile");
            Tests.Check(settings.InItemRange(10000) && !settings.InItemRange(10001), "100m boundary");
            var panel = new MenuPanel(settings, new List<Teammate>());
            panel.Click(206, 40);
            Tests.Check(panel.Current == Tab.Items, "Items tab");
            panel.Click(14, 64);
            Tests.Check(!settings[Option.Food] && settings[Option.Luggage], "food independent");
            panel.Click(290, 70);
            Tests.Check(!settings[Option.Luggage] && settings.ShowItems, "backpacks independent");
            panel.Click(290, 88);
            Tests.Check(!settings.ShowItems, "all items off");
            panel.Click(24, 88);
            panel.Click(16, 125);
            panel.Drag(0);
            panel.Release();
            Tests.Check(settings.InItemRange(5000000) && settings.RangeStep == 0, "all item distances");
            panel.Click(366, 130);
            panel.Drag(600);
            panel.Release();
            Tests.Check(settings.IconSize == 42 && settings.Width == 3, "item size independent");
            settings.Save(file);
            var restored = new OverlaySettings();
            restored.Load(file);
            Tests.Check(!restored[Option.ItemDistance] && !restored.ShowItems && restored.IconSize == 42 &&
                restored.ItemRangeStep == 0, "persist item settings");
            File.WriteAllText(file, "IconSize=-50\nItemRangeStep=700");
            restored.Load(file);
            Tests.Check(restored.IconSize == 18 && restored.ItemRangeStep == 30, "clamp item settings");
            panel.Click(22, 68);
            panel.Click(319, 44);
            Tests.Check(!settings.ShowItems && settings[Option.Food], "HUD master switch");
        }

        private static void TestFood()
        {
            var rules = new FoodRules();
            foreach (var tag in new[] { Item.ItemTags.PackagedFood, Item.ItemTags.Berry, Item.ItemTags.Mushroom,
                Item.ItemTags.GourmandRequirement, Item.ItemTags.Bird })
                Tests.Check(rules.Edible(new Item { itemTags = tag | Item.ItemTags.Mystical }), "tag " + tag);
            Tests.Check(!rules.Edible(new Item()), "unknown item");
            Tests.Check(!rules.Edible(new Item { Feedback = new ItemUseFeedback { useAnimation = "Heal" } }), "non-food");
            Tests.Check(rules.Edible(new Item { Feedback = new ItemUseFeedback { useAnimation = "Eat" } }), "eating animation");
            Tests.Check(rules.Edible(new Item { Action = new Action_PlayAnimation { animationName = "PlayerEat" } }), "default food action");
            Tests.Check(rules.Edible(new Item { Action = new Action_RestoreHunger() }), "restores hunger");
            Tests.Check(rules.Edible(new Item { Action = new Action_RandomMushroomEffect() }), "random mushrooms");
            Tests.Check(rules.Edible(new Item { Action = new Action_ModifyStatus
                { statusType = CharacterAfflictions.STATUSTYPE.Hunger, changeAmount = -.1f } }), "negative hunger");
            Tests.Check(!rules.Edible(new Item { Action = new Action_ModifyStatus
                { statusType = CharacterAfflictions.STATUSTYPE.Injury, changeAmount = -.2f } }), "healing");
        }

        private static void TestPickupStates()
        {
            var settings = new OverlaySettings();
            var local = new Character();
            var catalog = new ItemCatalog();
            var berry = new Item { itemTags = Item.ItemTags.Berry };
            var proxy = new FakeItem { realItemPrefab = berry };
            var box = new LuggageCursed();
            Luggage.ALL_LUGGAGE.AddRange(new Luggage[] { box, new Luggage(), new RespawnChest(), null,
                new Luggage { IsOpen = true }, new Luggage { isActiveAndEnabled = false } });
            Item.ALL_ITEMS.AddRange(new Item[] { berry, null, new Backpack(), new Backpack { itemState = ItemState.Held },
                new Item { itemTags = Item.ItemTags.Berry, itemState = ItemState.InBackpack },
                new Item { itemTags = Item.ItemTags.Berry, consuming = true },
                new Item { itemTags = Item.ItemTags.Berry, blockInteraction = true },
                new Item { itemTags = Item.ItemTags.Berry, activeInHierarchy = false },
                new Item { itemTags = Item.ItemTags.Mushroom, position = new Vector3 { z = 101 } } });
            FakeItem.Scene = new[] { proxy, null, new FakeItem(), new FakeItem { realItemPrefab = berry, pickedUp = true } };
            catalog.Refresh(settings, local, new Vector3(), 1);
            Tests.Check(catalog.Nearby.Count(x => x.Category == Option.Luggage) == 3, "all unopened case types");
            Tests.Check(catalog.Nearby.Count(x => x.Category == Option.Backpacks) == 1, "only loose pack");
            Tests.Check(catalog.Nearby.Count(x => x.Category == Option.Food) == 2, "loose and static food");
            box.IsOpen = true;
            proxy.pickedUp = true;
            berry.itemState = ItemState.Held;
            Tests.Check(catalog.Nearby.Count(x => x.Available) == 3, "hide before next scan");
            catalog.Refresh(settings, local, new Vector3(), 2);
            Tests.Check(catalog.Nearby.Count == 3, "discard used pickups");
            Luggage.ALL_LUGGAGE.Clear();
            Item.ALL_ITEMS.Clear();
            FakeItem.Scene = new FakeItem[0];
            catalog.Refresh(settings, new Character(), new Vector3(), 2.1f);
            Tests.Check(catalog.Nearby.Count == 0, "clear scene");
        }

        private static void TestProjection()
        {
            var settings = new OverlaySettings();
            var layout = new MarkerLayout();
            var overlay = new ItemOverlay();
            var probe = new OverlayTests.TextProbe();
            Character.localCharacter = new Character();
            Time.unscaledTime = 10;
            Item.ALL_ITEMS.AddRange(new[] {
                new Item { itemTags = Item.ItemTags.Berry, position = new Vector3 { z = 9 } },
                new Item { itemTags = Item.ItemTags.Berry, position = new Vector3 { z = -2 } },
                new Item { itemTags = Item.ItemTags.Berry, position = new Vector3 { z = 4 } },
                new Item { itemTags = Item.ItemTags.Mushroom, position = new Vector3 { x = 70, z = 3 } }
            });
            Luggage.ALL_LUGGAGE.Add(new Luggage { position = new Vector3 { z = 12 } });
            layout.Begin(800, 600, 0);
            overlay.Draw(new Camera(), new Vector3(), layout, probe, settings);
            Tests.Check(probe.Icons.Count == 2 && probe.Icons[0] == IconArt.Burger &&
                probe.Icons[1] == IconArt.Suitcase, "both categories at same position");
            Tests.Check(probe.Has("4m") && probe.Has("12m") && !probe.Has("9m"), "closest icon wins");
            settings[Option.ItemDistance] = settings[Option.Food] = false;
            layout.Begin(800, 600, 0);
            probe = new OverlayTests.TextProbe();
            overlay.Draw(new Camera(), new Vector3(), layout, probe, settings);
            Tests.Check(probe.Icons.Count == 1 && probe.Icons[0] == IconArt.Suitcase && probe.Lines.Count == 0,
                "live category and distance switches");
            layout.Begin(800, 600, 210);
            Tests.Check(!layout.DrawItem(probe, IconArt.Burger, 712, 82, 28, 2, true), "avoid spectator list");
            overlay.Clear();
            Item.ALL_ITEMS.Clear();
            Luggage.ALL_LUGGAGE.Clear();
            Character.localCharacter = null;
        }
    }
}
