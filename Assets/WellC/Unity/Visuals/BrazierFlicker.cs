using UnityEngine;
namespace WellC.Unity.Visuals
{
    public sealed class BrazierFlicker : MonoBehaviour
    {
        [SerializeField] private Light flameLight;
        [SerializeField] private float phase;
        public void Configure(Light light, float seed) { flameLight = light; phase = seed * 2.13f; }
        private void Update()
        {
            float wave = Mathf.Sin(Time.time * 6.3f + phase) * .07f + Mathf.Sin(Time.time * 17 + phase) * .035f;
            flameLight.intensity = 8 * (.94f + wave);
            transform.localScale = new Vector3(1 + wave * .4f, 1 + wave, 1 + wave * .4f);
        }
    }
}
