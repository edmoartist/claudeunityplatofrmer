using UnityEngine;

namespace Platformer.World
{
    /// <summary>
    /// Implemented by anything that reacts to a ground pound landing on it —
    /// buttons, cracked floors, switches. Keeps the player code decoupled from
    /// specific world objects.
    /// </summary>
    public interface IGroundPoundReactable
    {
        void OnGroundPound(GameObject source);
    }
}
