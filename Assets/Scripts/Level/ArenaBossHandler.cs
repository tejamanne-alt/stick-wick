using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: the Handler's set piece on his own ground (StoryArena, every third round). STUB: not built yet
    /// (the boss comes as a fighter, StoryArena.ArenaBossIn's fallback).</summary>
    public partial class StoryIntro
    {
        /// <summary>Set up his ground (walls, ways in, his set piece's things, the hero's place); false: use the fallback zone.</summary>
        bool HandlerGround() => false;
        /// <summary>Bring him in with his set piece; his Enemy (StoryArena adds him, his name, the slow-motion entrance), or null.</summary>
        Enemy HandlerSetPiece(float strength) => null;
        /// <summary>Every frame while he's in (his phases, the set piece).</summary>
        void HandlerTick() { }
        /// <summary>Leaving his ground (or a new run): put the set back as it was.</summary>
        void HandlerClear() { }
    }
}
