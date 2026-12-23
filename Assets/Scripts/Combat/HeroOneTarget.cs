using UnityEngine;

namespace ProjectInk
{
    /// <summary>ONE BLOW, ONE MAN (the story's combat and fight mode's story levels; the Tower keeps its own): whatever he
    /// strikes with, one man takes it: the one it was meant for if he's in reach, or else the nearest who is. Only CROSSFIRE,
    /// and the pipe's full turn, reach two, one in front of him and one behind.</summary>
    public partial class HeroController
    {
        /// <summary>The man this blow is for. `lo`..`hi`: how far in front of him it reaches (behind him: negative).</summary>
        Enemy OnlyMan(Enemy meant, float lo, float hi, float yTol = 1f)
        {
            Enemy best = null;
            float bestD = float.MaxValue;
            foreach (var e in Enemy.All)
            {
                if (e == null || !e.Alive || (!e.Targetable && !(e == meant && e.OnLedge)) || FloorDy(e) > yTol) continue;
                float dx = (e.transform.position.x - transform.position.x) * Facing;
                if (dx < lo || dx > hi) continue;
                if (e == meant) return e;
                if (Mathf.Abs(dx) < bestD) { bestD = Mathf.Abs(dx); best = e; }
            }
            return best;
        }

        /// <summary>Is this man spared: a blow for one, and he isn't the one?</summary>
        bool Spared(Enemy e, Enemy only) => Contact && e != only;
    }
}
