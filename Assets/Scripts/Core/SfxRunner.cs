using UnityEngine;

namespace MarsBloom
{
    /// Drives the sounds that live outside any one object (the charging hum, the background music): see Sfx.Tick.
    public class SfxRunner : MonoBehaviour
    {
        void Update() => Sfx.Tick();
    }
}
