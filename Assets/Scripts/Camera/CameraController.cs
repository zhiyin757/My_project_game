using Game;
using UnityEngine;

namespace BoardGame.Camera
{
    /// <summary>
    /// Static camera positioned via GameConfigs offset and rotation.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public bool IsInitialized { get; private set; }

        public void Initialize()
        {
            Vector3 offset = GameConfigs.Instance.CameraOffset;
            transform.position = offset;
            transform.rotation = Quaternion.Euler(GameConfigs.Instance.CameraRotation);
            IsInitialized = true;
        }
    }
}