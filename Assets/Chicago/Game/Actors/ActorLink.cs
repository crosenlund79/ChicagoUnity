using UnityEngine;

namespace Chicago
{
    /// <summary>Tells a physics query whose collider it met.</summary>
    public class ActorLink : MonoBehaviour
    {
        public object Owner;

        public static object OwnerOf(Collider2D c) => c != null && c.TryGetComponent(out ActorLink link) ? link.Owner : null;
    }
}
