using UnityEngine;

namespace Skybound
{
    [RequireComponent(typeof(Camera))]
    public sealed class SkyBackdrop : MonoBehaviour
    {
        public SpriteRenderer sky;
        Camera view;

        void Awake() => view = GetComponent<Camera>();

        void LateUpdate()
        {
            // 保持天空比例，支援不同視窗尺寸。
            view.orthographicSize = Mathf.Max(5.5f, 3.6f / view.aspect);
            var size = sky.sprite.bounds.size;
            float scale = 2 * view.orthographicSize * Mathf.Max(view.aspect / size.x, 1 / size.y);
            sky.transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
