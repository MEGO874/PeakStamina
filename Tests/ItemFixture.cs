using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine
{
    internal enum FindObjectsSortMode { None }

    internal class Object
    {
        public static implicit operator bool(Object obj) { return obj != null; }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode mode)
        {
            return (T[])(object)PeakStamina.FakeItem.Scene;
        }
    }

    internal struct Vector3
    {
        public float x, y, z;
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3 { x = a.x - b.x, y = a.y - b.y, z = a.z - b.z };
        }
    }

    internal sealed class Camera
    {
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            return new Vector3 { x = .5f + p.x / 100f, y = .5f, z = p.z };
        }
    }

    internal static class Time { public static float unscaledTime; }
    internal static class Debug { public static void LogException(Exception ex) { throw new Exception("Item drawing failed", ex); } }
    internal static class Mathf
    {
        public static int RoundToInt(float value) { return (int)Math.Round(value); }
        public static float Sqrt(float value) { return (float)Math.Sqrt(value); }
    }
}

namespace PeakStamina
{
    internal class SceneObject : UnityEngine.Object
    {
        public SceneObject gameObject { get { return this; } }
        public SceneObject transform { get { return this; } }
        public bool activeInHierarchy = true;
        public Vector3 position = new Vector3 { z = 5 };
        public Vector3 Center() { return position; }
    }

    internal sealed class FakeItem : SceneObject
    {
        public static FakeItem[] Scene = new FakeItem[0];
        public Item realItemPrefab;
        public bool pickedUp;
    }

    internal class Luggage : SceneObject
    {
        public static readonly List<Luggage> ALL_LUGGAGE = new List<Luggage>();
        public bool IsOpen;
        public bool isActiveAndEnabled = true;
    }

    internal sealed class LuggageCursed : Luggage { }
    internal sealed class RespawnChest : Luggage { }
    internal enum ItemState { Ground, Held, InBackpack }

    internal class Item : SceneObject
    {
        [Flags]
        public enum ItemTags { Mystical = 1, PackagedFood = 2, Berry = 4, Mushroom = 8, GourmandRequirement = 32, Bird = 128 }
        public static readonly List<Item> ALL_ITEMS = new List<Item>();
        public ItemTags itemTags;
        public ItemState itemState;
        public bool consuming, blockInteraction;
        public ItemUseFeedback Feedback;
        public ItemActionBase Action;

        public T GetComponent<T>() where T : class { return Feedback as T; }
        public void GetComponentsInChildren(bool inactive, List<ItemActionBase> actions)
        {
            actions.Clear();
            if (Action != null) actions.Add(Action);
        }
    }

    internal sealed class Backpack : Item { }
    internal sealed class ItemUseFeedback : UnityEngine.Object { public string useAnimation; }
    internal class ItemActionBase : UnityEngine.Object { }
    internal sealed class Action_RestoreHunger : ItemActionBase { }
    internal sealed class Action_RandomMushroomEffect : ItemActionBase { }
    internal sealed class Action_PlayAnimation : ItemActionBase { public string animationName; }
    internal static class CharacterAfflictions { public enum STATUSTYPE { Injury, Hunger } }
    internal sealed class Action_ModifyStatus : ItemActionBase
    {
        public CharacterAfflictions.STATUSTYPE statusType;
        public float changeAmount;
    }
}
