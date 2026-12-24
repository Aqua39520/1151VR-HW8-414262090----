using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Skybound
{
    public sealed class ClearScreen : MonoBehaviour
    {
        [SerializeField] string gameScene = "GameScene";

        void Update()
        {
            if (Pointer.current?.press.wasPressedThisFrame == true)
                SceneManager.LoadScene(gameScene);
        }
    }
}
