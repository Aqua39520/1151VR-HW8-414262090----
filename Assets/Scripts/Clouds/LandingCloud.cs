using UnityEngine;

namespace Skybound
{
    [RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
    public abstract class LandingCloud : MonoBehaviour
    {
        Rigidbody2D occupant;

        void OnCollisionEnter2D(Collision2D hit) => CheckLanding(hit);
        void OnCollisionStay2D(Collision2D hit) => CheckLanding(hit);

        void OnCollisionExit2D(Collision2D hit)
        {
            if (hit.rigidbody == occupant) occupant = null;
        }

        void CheckLanding(Collision2D hit)
        {
            var player = hit.rigidbody;
            if (!player || player == occupant || !player.TryGetComponent<PlayerController>(out _)) return;
            // 從平台觀察接觸，腳底落地的法線朝下。側面接觸後仍可轉為踩踏。
            for (int i = 0; i < hit.contactCount; i++)
            {
                if (hit.GetContact(i).normal.y > -.7f) continue;
                occupant = player;
                Land(player);
                break;
            }
        }

        protected abstract void Land(Rigidbody2D player);
    }
}
