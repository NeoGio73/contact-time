using UnityEngine;

namespace ContactTime
{
    /// <summary>
    /// A box the pointer is tested against but that is never drawn. Unity does not save a renderer's forceRenderingOff with the scene, so it is set again
    /// here when the lab starts: without it each box showed as a plain white block in the organic
    /// lab's browser build. The renderer stays enabled, so its bounds still answer the pointer.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class PointerZone : MonoBehaviour
    {
        void Awake()
        {
            GetComponent<Renderer>().forceRenderingOff = true;
        }
    }
}
