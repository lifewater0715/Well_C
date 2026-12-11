using UnityEngine;

namespace WellC.Unity
{
    public sealed class VehicleHazard : MonoBehaviour
    {
        [SerializeField] private float speed;
        [SerializeField] private float startX;
        [SerializeField] private int row;
        public void Configure(int lane, float x, float velocity)
        {
            row = lane; startX = x; speed = velocity; ResetPosition();
        }
        public void ResetPosition() { transform.localPosition = new Vector3(startX, 0.6f, row); }
        public bool Advance(float seconds, Vector2Int player)
        {
            float oldX = transform.localPosition.x;
            float nextX = oldX + speed * seconds;
            bool hit = player.y == row && player.x >= Mathf.Min(oldX, nextX) - 1.05f
                && player.x <= Mathf.Max(oldX, nextX) + 1.05f;
            if (nextX > 7.5f) nextX = -7.5f;
            if (nextX < -7.5f) nextX = 7.5f;
            transform.localPosition = new Vector3(nextX, 0.6f, row);
            return hit;
        }
        public bool Touches(Vector2Int player)
        {
            return player.y == row && Mathf.Abs(transform.localPosition.x - player.x) <= 1.05f;
        }
    }
}
