using Peak.Afflictions;

namespace Peak.Afflictions
{
    internal sealed class Affliction
    {
        public enum AfflictionType { InfiniteStamina }
    }
}

namespace PeakStamina
{
    internal sealed class EffectList
    {
        public bool Active;
        public bool HasAfflictionType(Affliction.AfflictionType type, out Affliction effect)
        {
            effect = null;
            return Active && type == Affliction.AfflictionType.InfiniteStamina;
        }

        public static implicit operator bool(EffectList value) { return value != null; }
    }

    internal sealed class Character
    {
        public static Character localCharacter;
        public bool IsLocal = true;
        public bool infiniteStam;
        public CharacterData data = new CharacterData();
        public PlayerGhost Ghost;
        public bool IsPlayerControlled = true;
        public string characterName;
        public readonly Character refs;
        public readonly EffectList afflictions = new EffectList();

        public Character() { refs = this; }
        public static implicit operator bool(Character value) { return value != null; }
    }

    internal static class ModeTests
    {
        public static void Run()
        {
            var mode = new StaminaMode();
            Tests.Check(!mode.Enabled, "default off");
            mode.Toggle();
            Tests.Check(mode.Enabled, "menu turns stamina on");
            mode.Toggle();
            Tests.Check(!mode.Enabled, "menu turns stamina off");
            Tests.Check(!mode.UpdateKey(true, true, false), "unfocused or typing");
            Tests.Check(!mode.UpdateKey(true, true, true), "held on return");
            mode.UpdateKey(false, false, false);
            Tests.Check(mode.UpdateKey(true, true, true), "toggle before spawn");
            Tests.Check(mode.Enabled, "remember intent");
            var own = new Character();
            Character.localCharacter = own;
            Tests.Check(!mode.UpdateKey(false, true, true), "holding does not toggle again");
            Tests.Check(own.infiniteStam, "first local character");
            own.infiniteStam = false;
            mode.Refresh();
            Tests.Check(own.infiniteStam, "effect expiration");
            var replacement = new Character { data = null };
            Character.localCharacter = replacement;
            mode.Refresh();
            Tests.Check(!own.infiniteStam && !replacement.infiniteStam, "release old, wait for new");
            replacement.data = new CharacterData();
            mode.Refresh();
            Tests.Check(replacement.infiniteStam, "restore after scene change");
            Press(mode);
            Tests.Check(!mode.Enabled && !replacement.infiniteStam, "second press off");
            Press(mode);
            replacement.afflictions.Active = true;
            Press(mode);
            Tests.Check(replacement.infiniteStam, "keep active sugar rush");
            replacement.afflictions.Active = false;
            Press(mode);
            Press(mode);
            Tests.Check(replacement.infiniteStam, "leave preexisting flag alone");
            Character.localCharacter = new Character { IsLocal = false };
            Press(mode);
            Tests.Check(!Character.localCharacter.infiniteStam, "skip other player's character");
            Character.localCharacter = null;
            mode.Refresh();
        }

        private static void Press(StaminaMode mode)
        {
            mode.UpdateKey(false, false, false);
            mode.UpdateKey(true, true, true);
        }
    }
}
