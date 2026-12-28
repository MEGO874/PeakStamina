using Peak.Afflictions;

namespace PeakStamina
{
    internal sealed class StaminaMode
    {
        private Character owner;
        private bool held;
        public bool Enabled { get; private set; }

        public bool UpdateKey(bool pressed, bool isDown, bool allowToggle)
        {
            bool toggle = pressed && !held && allowToggle;
            held = isDown;
            if (toggle) Toggle();
            else if (Enabled) Refresh();
            return toggle;
        }

        public void Toggle()
        {
            Enabled = !Enabled;
            Refresh();
        }

        public void Refresh()
        {
            var current = Character.localCharacter;
            if (!Enabled || owner != current) Release();
            if (!Enabled || !current || current.data == null || !current.IsLocal || current.infiniteStam) return;
            current.infiniteStam = true;
            owner = current;
        }

        public void Release()
        {
            var previous = owner;
            owner = null;
            if (!previous || !previous.infiniteStam) return;

            // Sugar Rush uses the same flag. Leave it to the game until the effect expires.
            var effects = previous.refs == null ? null : previous.refs.afflictions;
            Affliction active;
            if (effects && effects.HasAfflictionType(Affliction.AfflictionType.InfiniteStamina, out active)) return;
            previous.infiniteStam = false;
        }
    }
}
