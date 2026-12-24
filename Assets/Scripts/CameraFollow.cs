using UnityEngine;

namespace Skybound
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        [SerializeField] float verticalOffset = 2;

        void LateUpdate()
        {
            Vector3 position = transform.position;
            position.y = target.position.y + verticalOffset;
            transform.position = position;
        }
    }
}
