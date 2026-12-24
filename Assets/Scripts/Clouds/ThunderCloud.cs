using UnityEngine;

namespace Skybound
{
    public sealed class ThunderCloud : MonoBehaviour
    {
        public enum Phase { Safe, Warning, Discharge }
        public Phase State { get; private set; }
        [SerializeField, Min(.01f)] float safeTime = 2.5f;
        [SerializeField, Min(.01f)] float warningTime = .7f;
        [SerializeField, Min(.01f)] float dischargeTime = .8f;
        [SerializeField, Min(.05f)] float flashPeriod = .23f;
        public ParticleSystem sparks;
        SpriteRenderer cloud;
        Color resting;
        PlayerController touching;
        float elapsed;

        void Awake()
        {
            cloud = GetComponent<SpriteRenderer>();
            resting = cloud.color;
        }

        void FixedUpdate()
        {
            elapsed = Mathf.Repeat(elapsed + Time.fixedDeltaTime, safeTime + warningTime + dischargeTime);
            var phase = elapsed < safeTime ? Phase.Safe :
                elapsed < safeTime + warningTime ? Phase.Warning : Phase.Discharge;
            float light = .5f + .5f * Mathf.Cos(elapsed * Mathf.PI * 2 / flashPeriod);
            if (phase == Phase.Discharge && State != phase)
            {
                sparks.Emit(32);
                // 即使玩家靜止進入休眠，也要在開始放電時判定。
                if (touching) touching.Respawn();
            }
            State = phase;
            cloud.color = phase == Phase.Safe ? resting : phase == Phase.Warning ?
                Color.Lerp(resting, new Color(1, .79f, .45f), light) :
                Color.Lerp(new Color(.62f, .48f, 1), Color.white, light);
        }

        void OnCollisionEnter2D(Collision2D hit)
        {
            if (!hit.gameObject.TryGetComponent<PlayerController>(out var player)) return;
            touching = player;
            if (State == Phase.Discharge) player.Respawn();
        }

        void OnCollisionExit2D(Collision2D hit)
        {
            if (touching && hit.gameObject == touching.gameObject) touching = null;
        }
    }
}
