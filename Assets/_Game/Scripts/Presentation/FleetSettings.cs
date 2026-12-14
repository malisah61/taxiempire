using UnityEngine;

namespace Taxi
{
    [CreateAssetMenu(menuName = "Taxi Empire/Economy taxi")]
    public sealed class FleetSettings : ScriptableObject
    {
        public Balance balance = new Balance();
        [Range(30, 60)] public int frameRate = 30;
    }
}
