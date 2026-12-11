using UnityEngine;
using UnityEngine.UI;
using WellC.Core;

namespace WellC.Unity
{
    // A screen-facing world anchor keeps Korean text sharp over the pixel-rendered world.
    public sealed class NearestScrapGuide : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Font koreanFont;
        private GameSession session;
        private GameObject panel;
        private RectTransform panelRect;
        private Canvas canvas;
        public Transform Target { get; private set; }

        public void Configure(Camera camera, Font font) { worldCamera = camera; koreanFont = font; }

        private void Start()
        {
            session = GetComponent<GameSession>();
            var root = new GameObject("Scrap guide canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 600);
            scaler.matchWidthOrHeight = .5f;
            panel = new GameObject("Nearest scrap instruction", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            panelRect = panel.GetComponent<RectTransform>();
            panelRect.sizeDelta = new Vector2(190, 36);
            panelRect.pivot = new Vector2(.5f, 0);
            panel.GetComponent<Image>().color = new Color(.075f, .08f, .075f, .91f);
            panel.GetComponent<Image>().raycastTarget = false;
            var label = new GameObject("고철을 수집하세요!", typeof(RectTransform), typeof(Text), typeof(Shadow));
            label.transform.SetParent(panel.transform, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>();
            text.font = koreanFont;
            text.fontSize = 19;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = "고철을 수집하세요!";
            text.color = new Color(.94f, .91f, .75f);
            text.raycastTarget = false;
            panel.SetActive(false);
        }

        private void LateUpdate()
        {
            if (panel == null || session == null || session.Game == null) return;
            Target = null;
            if (session.Game.Status != GameStatus.Playing || worldCamera == null)
            { panel.SetActive(false); return; }
            double best = double.MaxValue;
            foreach (var pickup in session.World.Pickups)
                if (pickup.Available) Consider(pickup.transform, pickup.Cell, ref best);
            foreach (var drop in session.DroppedScrap)
                Consider(drop.transform, drop.Cell, ref best);
            if (Target == null) { panel.SetActive(false); return; }
            Vector3 anchor = Target.position + Vector3.up * .65f;
            Vector3 viewport = worldCamera.WorldToViewportPoint(anchor);
            if (viewport.z <= 0 || viewport.x < .03f || viewport.x > .97f || viewport.y < .08f || viewport.y > .88f)
            { panel.SetActive(false); return; }
            var canvasRect = (RectTransform)canvas.transform;
            panelRect.anchoredPosition = new Vector2((viewport.x - .5f) * canvasRect.rect.width,
                (viewport.y - .5f) * canvasRect.rect.height);
            panel.SetActive(true);
        }

        private void Consider(Transform candidate, Vector2Int cell, ref double best)
        {
            double dx = cell.x - session.World.Player.LogicalX, dz = cell.y - session.World.Player.Cell.y;
            double distance = dx * dx + dz * dz;
            if (distance >= best) return;
            best = distance; Target = candidate;
        }
    }
}
