using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Skybound
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0)] float speed = 6;
        [SerializeField, Min(0)] float jumpImpulse = 13;
        [SerializeField] float fallDistance = 6;
        [SerializeField] string clearScene = "ClearScene";

        readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        static readonly int Walking = Animator.StringToHash("Walking");
        Rigidbody2D body;
        AudioSource jumpSound;
        Animator animator;
        Vector2 spawn;
        float fallLimit;
        int direction;
        bool jumpRequested;
        bool finished;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            jumpSound = GetComponent<AudioSource>();
            animator = GetComponentInChildren<Animator>();
            spawn = body.position;
            fallLimit = spawn.y - fallDistance;
        }

        void Update()
        {
            var keys = Keyboard.current;
            direction = (keys?.rightArrowKey.isPressed == true ? 1 : 0)
                      - (keys?.leftArrowKey.isPressed == true ? 1 : 0);
            jumpRequested |= keys?.spaceKey.wasPressedThisFrame == true;
            if (direction != 0)
                transform.localScale = new Vector3(direction, 1, 1);
            animator.SetBool(Walking, direction != 0);
        }

        Collider2D Support()
        {
            // 只接受腳下支撐，撞牆或頂到平台都不能再跳。
            int count = body.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                var hit = contacts[i];
                if (hit.normal.y > 0.7f)
                    return hit.collider.attachedRigidbody == body ? hit.otherCollider : hit.collider;
            }
            return null;
        }

        public void SetCheckpoint(Vector2 position)
        {
            spawn = position;
            // 存點下方還有平台，先重生，避免落回前半段。
            fallLimit = spawn.y - Mathf.Min(fallDistance, 1.5f);
        }

        public void Respawn()
        {
            body.position = spawn;
            body.linearVelocity = Vector2.zero;
            jumpRequested = false;
        }

        void FixedUpdate()
        {
            if (body.position.y < fallLimit)
            {
                Respawn();
                return;
            }

            var floor = Support();
            float target = direction * speed;
            if (floor && floor.TryGetComponent<IceCloud>(out var ice))
            {
                float rate = direction == 0 ? ice.deceleration : ice.acceleration;
                target = Mathf.MoveTowards(body.linearVelocityX, target, rate * Time.fixedDeltaTime);
            }
            else if (floor && floor.TryGetComponent<MovingCloud>(out var moving))
                target += moving.SurfaceSpeed;
            body.linearVelocityX = target;
            if (jumpRequested && body.linearVelocityY <= 0.05f && floor)
                Jump(jumpImpulse);
            jumpRequested = false;
        }

        public void Jump(float impulse)
        {
            body.AddForce(Vector2.up * impulse, ForceMode2D.Impulse);
            if (jumpSound) jumpSound.Play();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (finished || !other.TryGetComponent<GoalFlag>(out _)) return;
            finished = true;
            SceneManager.LoadScene(clearScene);
        }
    }
}
