using UnityEngine;

namespace Skybound
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class MovingCloud : MonoBehaviour
    {
        public enum StartDirection { Left, Right }
        [SerializeField, Min(0)] float speed = 1.2f;
        [SerializeField, Min(0)] float distance = .55f;
        [SerializeField] StartDirection direction = StartDirection.Right;
        Rigidbody2D body;
        float origin;
        int sign;
        public float SurfaceSpeed { get; private set; }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            origin = body.position.x;
            sign = direction == StartDirection.Right ? 1 : -1;
        }

        void FixedUpdate()
        {
            var position = body.position;
            float target = origin + sign * distance;
            float x = Mathf.MoveTowards(position.x, target, speed * Time.fixedDeltaTime);
            if (x == target) sign *= -1;
            // 以實際位移計算折返那一步的載客速度。
            SurfaceSpeed = (x - position.x) / Time.fixedDeltaTime;
            body.MovePosition(new Vector2(x, position.y));
        }
    }
}
