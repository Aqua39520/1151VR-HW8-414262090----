using UnityEngine;

namespace Skybound
{
    public sealed class BounceCloud : LandingCloud
    {
        [SerializeField, Min(0)] float impulse = 18.38f; // 13 × √2，跳高與初速平方成正比
        public ParticleSystem sparks;

        protected override void Land(Rigidbody2D player)
        {
            player.linearVelocityY = 0;
            player.GetComponent<PlayerController>().Jump(impulse);
            sparks.Emit(24);
        }
    }
}
