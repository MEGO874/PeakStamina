using System.Collections.Generic;

namespace PeakStamina
{
    internal sealed class PlayerRoster
    {
        public readonly List<Teammate> Team = new List<Teammate>();
        public readonly List<Character> Characters = new List<Character>();
        private readonly List<Teammate> rows = new List<Teammate>();

        public void Refresh()
        {
            Team.Clear();
            Characters.Clear();
            if (!Character.localCharacter || !Character.localCharacter.data) return;
            var players = PlayerHandler.GetAllPlayerCharacters();
            if (players == null) return;
            foreach (var character in players)
            {
                if (!character || !character.data || !character.IsPlayerControlled) continue;
                if (Team.Count == rows.Count) rows.Add(new Teammate());
                var member = rows[Team.Count];
                member.Local = character.IsLocal;
                member.Name = Teammate.Clean(character.characterName);
                member.State = Teammate.Classify(character.data.dead, character.data.passedOut, character.data.fullyPassedOut);
                member.HasLocation = false;
                ReadSpectator(character, member);
                Characters.Add(character);
                Team.Add(member);
            }
        }

        private static void ReadSpectator(Character player, Teammate member)
        {
            var ghost = player.Ghost;
            bool active = member.State == Condition.Dead && ghost && ghost.m_owner == player;
            Character target = active ? ghost.m_target : null;
            if (member.Local && member.State != Condition.Alive && MainCameraMovement.specCharacter)
            {
                target = MainCameraMovement.specCharacter;
                active = true;
            }
            member.SetTarget(active, target ? Teammate.Clean(target.characterName) : null, target && target.IsLocal);
        }
    }
}
