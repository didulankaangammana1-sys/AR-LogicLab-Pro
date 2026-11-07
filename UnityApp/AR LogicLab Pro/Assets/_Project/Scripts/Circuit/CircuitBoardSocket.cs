using UnityEngine;

namespace ARLogicLab.Circuit
{
    [DisallowMultipleComponent]
    public sealed class CircuitBoardSocket : MonoBehaviour
    {
        public int SocketNumber { get; private set; }
        public GameObject Occupant { get; private set; }
        public bool IsOccupied { get { return Occupant != null; } }

        public void Initialize(int socketNumber) { SocketNumber = socketNumber; }

        public bool TryOccupy(GameObject item)
        {
            if (item == null || IsOccupied) return false;
            Occupant = item;
            return true;
        }

        public void Clear() { Occupant = null; }
    }
}
