using UnityEngine;

namespace ShapeSort.Interaction
{
    /// <summary>
    /// Marks the trigger volume over the placement area. A shape that comes to rest inside it stays put;
    /// a shape that comes to rest anywhere else returns to its start position.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PlacementZone : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }
    }
}
