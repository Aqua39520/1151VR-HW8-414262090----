using UnityEngine;

namespace Skybound
{
    public sealed class CheckpointCloud : LandingCloud
    {
        public SpriteRenderer sign;
        public Sprite savedSign;

        protected override void Land(Rigidbody2D player)
        {
            var platform = GetComponent<BoxCollider2D>().bounds;
            float radius = player.GetComponent<CircleCollider2D>().bounds.extents.y;
            // 一律從雲頂中央重生，避免記下邊緣或滑行中的位置。
            player.GetComponent<PlayerController>().SetCheckpoint(
                new Vector2(platform.center.x, platform.max.y + radius + .04f));
            sign.sprite = savedSign;
        }
    }
}
