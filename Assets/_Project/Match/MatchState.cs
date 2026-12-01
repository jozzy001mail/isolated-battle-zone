// Isolated: Battle Zone — Match state enum
// The match phases, in order. MatchManager owns transitions; the HUD,
// safe zone and spawners only read the current state.

namespace IsolatedBattleZone.Match
{
    public enum MatchState
    {
        Menu,       // main menu / no match running
        Lobby,      // pre-match lobby, players joining
        Aircraft,   // flying over the island, players jump when ready
        Parachute,  // players are falling / parachuting in
        Combat,     // loot + fight, safe zone active
        FinalCircle,// last safe-zone phase
        Victory,    // winner decided, victory screen
        Results     // match statistics, then return to lobby
    }
}
