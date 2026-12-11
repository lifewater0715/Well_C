using UnityEngine;
using DG.Tweening;

namespace WellC.Unity
{
    public sealed class ScrapDropView : MonoBehaviour
    {
        private Sequence scatter;
        private Transform flight;
        public int Id { get; private set; }
        public Vector2Int Cell { get; private set; }
        public void Configure(int id, Vector2Int cell)
        {
            Id = id; Cell = cell;
            transform.localPosition = new Vector3(cell.x, 0.45f, cell.y);
        }

        public void ScatterFrom(Vector3 worldOrigin)
        {
            var visual = GetComponent<ScrapVisual>();
            if (visual == null || visual.VisualTransform == null) return;
            StopScatter();
            if (flight == null)
            {
                flight = new GameObject("Scrap scatter flight").transform;
                flight.SetParent(transform, false);
                visual.VisualTransform.SetParent(flight, false);
            }
            // Only the flight pivot moves. Cell and the collection root stay at the landing tile.
            flight.localPosition = transform.InverseTransformPoint(worldOrigin);
            flight.localRotation = Quaternion.identity;
            float duration = .46f + (Id % 3) * .055f;
            float height = .85f + (Id % 3) * .16f;
            scatter = DOTween.Sequence().SetTarget(this);
            scatter.Append(flight.DOLocalJump(Vector3.zero, height, 1, duration).SetEase(Ease.OutQuad));
            scatter.Join(flight.DOLocalRotate(new Vector3(0, 360, 360), duration, RotateMode.FastBeyond360).SetEase(Ease.Linear));
            scatter.AppendCallback(() => flight.localRotation = Quaternion.identity);
            scatter.Append(flight.DOLocalJump(Vector3.zero, .13f, 1, .16f));
            scatter.OnComplete(() => { flight.localPosition = Vector3.zero; scatter = null; });
        }

        private void OnDisable() { StopScatter(); }
        private void OnDestroy() { StopScatter(); }
        private void StopScatter()
        {
            if (scatter != null) scatter.Kill();
            scatter = null;
            if (flight == null) return;
            flight.localPosition = Vector3.zero;
            flight.localRotation = Quaternion.identity;
        }
    }
}
