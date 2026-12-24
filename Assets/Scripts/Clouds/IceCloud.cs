using UnityEngine;

namespace Skybound
{
    public sealed class IceCloud : MonoBehaviour
    {
        [Min(.1f)] public float acceleration = 21;
        [Min(.1f)] public float deceleration = 4;
    }
}
