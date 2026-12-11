using UnityEngine;
namespace WellC.Unity.Visuals
{
    public sealed class QuarterViewCamera : MonoBehaviour
    {
        private Vector3 focus;
        private bool initialized;
        public void ResetFollow() { initialized = false; }
        public void Follow(Camera camera, Vector3 player, bool immediate = false)
        {
            camera.rect = new Rect(0, 0, 1, 1);
            Quaternion rotation = Quaternion.Euler(50, -25, 0);
            camera.transform.rotation = rotation;
            Vector3 target = new Vector3(player.x, .3f, player.z + 1.8f);
            if (!initialized || immediate) { focus = target; initialized = true; }
            else focus = Vector3.Lerp(focus, target, 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime));
            camera.transform.position = focus - rotation * Vector3.forward * 30;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            camera.orthographicSize = Mathf.Max(4.3f, 3.5f / aspect);
        }
        public void Fit(Camera camera) { Follow(camera, Vector3.zero, true); }
    }
}
