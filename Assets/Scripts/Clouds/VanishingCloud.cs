using UnityEngine;

namespace Skybound
{
    public sealed class VanishingCloud : LandingCloud
    {
        [SerializeField, Min(.01f)] float countdown = 1.5f;
        [SerializeField, Min(0)] float hiddenTime = 3;
        [SerializeField, Min(.05f)] float flashPeriod = .24f;
        SpriteRenderer[] layers;
        Color[] colors;
        BoxCollider2D box;
        float elapsed;
        bool active;
        readonly Collider2D[] overlaps = new Collider2D[8];

        void Awake()
        {
            box = GetComponent<BoxCollider2D>();
            layers = GetComponentsInChildren<SpriteRenderer>();
            colors = System.Array.ConvertAll(layers, layer => layer.color);
        }

        protected override void Land(Rigidbody2D player)
        {
            if (active) return;
            active = true;
            elapsed = 0;
        }

        void FixedUpdate()
        {
            if (!active) return;
            elapsed += Time.fixedDeltaTime;
            if (elapsed + .00001f < countdown)
            {
                float alpha = Mathf.Lerp(1, .12f, elapsed / countdown) *
                    (.8f + .2f * Mathf.Cos(elapsed * 2 * Mathf.PI / flashPeriod));
                for (int i = 0; i < layers.Length; i++)
                    layers[i].color = colors[i] * new Color(1, 1, 1, alpha);
                return;
            }
            if (box.enabled)
            {
                box.enabled = false;
                foreach (var layer in layers) layer.enabled = false;
            }
            if (elapsed + .00001f < countdown + hiddenTime) return;

            // 關閉的碰撞器沒有有效 bounds，改以原始盒形範圍檢查。
            Vector2 size = Vector2.Scale(box.size, transform.lossyScale);
            int count = Physics2D.OverlapBox(transform.TransformPoint(box.offset),
                new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y)) + Vector2.one * .04f,
                transform.eulerAngles.z, ContactFilter2D.noFilter, overlaps);
            for (int i = 0; i < count; i++)
                if (overlaps[i].GetComponentInParent<PlayerController>()) return;
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].color = colors[i];
                layers[i].enabled = true;
            }
            box.enabled = true;
            active = false;
        }
    }
}
