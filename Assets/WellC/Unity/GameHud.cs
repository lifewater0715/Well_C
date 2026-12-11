using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using WellC.Core;

namespace WellC.Unity
{
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private Sprite[] sprites;
        [SerializeField] private Font font;
        [SerializeField] private Canvas canvas;
        [SerializeField] private Text stage, scrap, revenue, message, warning, resultScrap, resultRevenue, reason;
        [SerializeField] private Image warningPanel, resultPanel, recoveryFill;
        [SerializeField] private RectTransform recoveryFrame, shade, resultRoot;
        [SerializeField] private Image[] actions;
        private GameSession session;
        private GridInput input;

        private void Awake()
        {
            session = GetComponent<GameSession>();
            input = GetComponent<GridInput>();
            if (canvas == null) BuildView();
            ConnectControls();
            for (int i = 1; i < actions.Length; i++)
            {
                Button control = actions[i].GetComponent<Button>();
                if (control.onClick.GetPersistentEventCount() > 0) continue;
                int action = i;
                control.onClick.AddListener(() => HandleAction(action));
            }
        }

        public void Configure(Sprite[] pack, Font labelFont)
        {
            sprites = pack;
            font = labelFont;
        }

        private Sprite FindSprite(string spriteName)
        {
            if (sprites != null)
                foreach (Sprite sprite in sprites)
                    if (sprite != null && sprite.name == spriteName) return sprite;
            return null;
        }

        // The same view is saved in the scene for editing and created for newly generated scenes.
        public void BuildView()
        {
            if (canvas != null) return;
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("WallCheon UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(180, 320);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Transform parent = root.transform;
            Image scrapPlate = Picture(parent, "Carried scrap", "HUD_Scrap_Blank");
            Place(scrapPlate.rectTransform, new Rect(6, 6, 62, 18));
            scrap = Label(scrapPlate.transform, "Scrap count", new Rect(17, 1, 42, 15), "0", 9);
            Image coinPlate = Picture(parent, "Sales revenue", "HUD_Coin_Blank");
            Place(coinPlate.rectTransform, new Rect(6, 26, 62, 18));
            revenue = Label(coinPlate.transform, "Revenue", new Rect(17, 1, 42, 15), "0", 7);
            Image stagePlate = Picture(parent, "Stage", "StagePlate_Blank");
            Place(stagePlate.rectTransform, new Rect(72, 6, 64, 16));
            stage = Label(stagePlate.transform, "Stage number", new Rect(3, 0, 58, 16), "STAGE 1", 8);
            Image toast = Picture(parent, "Objective", "Toast_Blank");
            Place(toast.rectTransform, new Rect(6, 48, 168, 22));
            toast.type = Image.Type.Sliced;
            message = Label(toast.transform, "Objective text", new Rect(7, 2, 156, 18), "고철을 모아 판매소로 돌아오세요!", 6);
            warningPanel = Picture(parent, "Hazard warning", "WarningBanner_Blank");
            warning = Label(warningPanel.transform, "Warning text", new Rect(5, 4, 142, 24), "", 8);
            warning.color = new Color(1, .56f, .36f);
            warningPanel.gameObject.SetActive(false);
            Image bar = Picture(parent, "Recovery timer", "Bar_Frame_Large");
            recoveryFrame = bar.rectTransform;
            recoveryFill = Picture(bar.transform, "Time remaining", "Bar_Fill_Large_Red");
            Place(recoveryFill.rectTransform, new Rect(3, 3, 118, 6));
            recoveryFill.type = Image.Type.Filled;
            recoveryFill.fillMethod = Image.FillMethod.Horizontal;
            recoveryFill.fillOrigin = 0;
            recoveryFrame.gameObject.SetActive(false);
            Label(parent, "Controls hint", new Rect(6, 300, 168, 16), "탭 · 스와이프 / WASD 이동  |  초록 SELL에서 판매", 6);
            actions = new Image[7];
            for (int i = 1; i <= 5; i++)
            {
                string spriteName = "IconBtn_ArrowRight";
                if (i == 2) spriteName = "IconBtn_ArrowLeft";
                if (i == 5) spriteName = "IconBtn_Retry";
                actions[i] = Picture(parent, "Action " + i, spriteName);
                if (i == 1 || i == 3)
                {
                    Image arrow = Picture(actions[i].transform, "Direction", "Icon_ArrowRight");
                    Place(arrow.rectTransform, new Rect(5, 5, 14, 14));
                    arrow.rectTransform.pivot = new Vector2(.5f, .5f);
                    arrow.rectTransform.anchoredPosition = new Vector2(12, -12);
                    float angle = 90;
                    if (i == 3) angle = -90;
                    arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                    actions[i].sprite = FindSprite("IconBtn_Blank");
                }
            }
            Image dimmer = Picture(parent, "Result dimmer", "");
            dimmer.color = new Color(.04f, .03f, .02f, .72f);
            shade = dimmer.rectTransform;
            var result = new GameObject("Stage result", typeof(RectTransform));
            result.transform.SetParent(parent, false);
            resultRoot = result.GetComponent<RectTransform>();
            resultPanel = Picture(result.transform, "Result panel", "Panel_GameOver");
            Place(resultPanel.rectTransform, new Rect(0, 0, 152, 94));
            Image scrapRow = Picture(result.transform, "Result scrap", "ResultRow_Scrap");
            Place(scrapRow.rectTransform, new Rect(12, 99, 128, 18));
            resultScrap = Label(scrapRow.transform, "Carried total", new Rect(73, 1, 51, 16), "0", 8);
            Image coinRow = Picture(result.transform, "Result sales", "ResultRow_Coin");
            Place(coinRow.rectTransform, new Rect(12, 119, 128, 18));
            resultRevenue = Label(coinRow.transform, "Sales total", new Rect(65, 1, 59, 16), "0", 7);
            reason = Label(result.transform, "Result reason", new Rect(2, 140, 148, 19), "", 7);
            actions[6] = Picture(parent, "Play again", "Btn_Wide_Retry");
            shade.gameObject.SetActive(false);
            resultRoot.gameObject.SetActive(false);
            actions[6].gameObject.SetActive(false);
            LayoutView();
            ConnectControls();
        }

        public void ConnectControls()
        {
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
            EventSystem events = Object.FindFirstObjectByType<EventSystem>();
            if (events == null)
            {
                var eventObject = new GameObject("UI EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventObject.transform.SetParent(transform, false);
                events = eventObject.GetComponent<EventSystem>();
            }
            if (events.GetComponent<BaseInputModule>() == null) events.gameObject.AddComponent<InputSystemUIInputModule>();
            foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
                image.raycastTarget = image.transform.parent == canvas.transform || image == resultPanel;
            for (int i = 1; i < actions.Length; i++)
            {
                Image image = actions[i];
                image.raycastTarget = true;
                Button control = image.GetComponent<Button>();
                if (control == null) control = image.gameObject.AddComponent<Button>();
                control.targetGraphic = image;
                control.transition = Selectable.Transition.SpriteSwap;
                string spriteName = "IconBtn_Blank";
                if (i == 2) spriteName = "IconBtn_ArrowLeft";
                if (i == 4) spriteName = "IconBtn_ArrowRight";
                if (i == 5) spriteName = "IconBtn_Retry";
                if (i == 6) spriteName = "Btn_Wide_Retry";
                image.sprite = FindSprite(spriteName);
                var states = new SpriteState();
                states.pressedSprite = FindSprite(spriteName + "_Pressed");
                states.selectedSprite = image.sprite;
                states.highlightedSprite = image.sprite;
                control.spriteState = states;
                control.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        public void HandleAction(int action)
        {
            if (session == null) session = GetComponent<GameSession>();
            if (input == null) input = GetComponent<GridInput>();
            if (session == null || session.Game == null) return;
            bool playing = session.Game.Status == GameStatus.Playing;
            if ((action == 5 && playing) || (action == 6 && !playing))
            {
                session.Restart();
                return;
            }
            if (!playing) return;
            if (action == 1) input.QueueMove(Vector2Int.up);
            if (action == 2) input.QueueMove(Vector2Int.left);
            if (action == 3) input.QueueMove(Vector2Int.down);
            if (action == 4) input.QueueMove(Vector2Int.right);
        }

        private Image Picture(Transform parent, string objectName, string spriteName)
        {
            var obj = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image image = obj.GetComponent<Image>();
            image.sprite = FindSprite(spriteName);
            image.raycastTarget = false;
            return image;
        }

        private Text Label(Transform parent, string objectName, Rect rect, string value, int size)
        {
            var obj = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            Text label = obj.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(.94f, .92f, .87f);
            label.raycastTarget = false;
            label.text = value;
            Place(label.rectTransform, rect);
            return label;
        }

        private static void Place(RectTransform rect, Rect bounds)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
        }

        private void LayoutView()
        {
            float scale, width, height;
            HudLayout.Layout(out scale, out width, out height);
            for (int i = 1; i <= 6; i++) Place(actions[i].rectTransform, HudLayout.ActionRect(i, width, height));
            Place(warningPanel.rectTransform, new Rect(width / 2 - 76, 74, 152, 32));
            Place(recoveryFrame, new Rect(width / 2 - 62, 108, 124, 12));
            Place(shade, new Rect(0, 0, width, height));
            Place(resultRoot, new Rect(width / 2 - 76, height / 2 - 96, 152, 160));
            Transform hint = canvas.transform.Find("Controls hint");
            Place((RectTransform)hint, new Rect(6, height - 18, width - 12, 16));
        }

        private void LateUpdate()
        {
            if (canvas == null || session == null || session.Game == null) return;
            LayoutView();
            ScrapGame game = session.Game;
            bool playing = game.Status == GameStatus.Playing;
            stage.text = "STAGE " + session.Campaign.CurrentStage.Number;
            scrap.text = game.Wallet.CarriedScrap.ToString();
            revenue.text = game.Wallet.TotalRevenue.ToString("N0");
            message.text = "남은 고철 " + session.RemainingMapScrap + "개  ·  수집 후 SELL로!\n" + session.Message;
            string alert = HazardStatus();
            if (game.Recovery.IsActive)
            {
                alert = "고철 회수! " + game.Recovery.CollectedScrap + "/" + game.Recovery.RequiredScrap + "  " + game.Recovery.SecondsRemaining.ToString("F1") + "초";
                recoveryFill.fillAmount = (float)(game.Recovery.SecondsRemaining / (game.Recovery.RequiredScrap * game.Rules.RecoverySecondsPerMissingScrap));
            }
            recoveryFrame.gameObject.SetActive(playing && game.Recovery.IsActive);
            warningPanel.gameObject.SetActive(playing && alert.Length > 0);
            warning.text = alert;
            shade.gameObject.SetActive(!playing);
            resultRoot.gameObject.SetActive(!playing);
            for (int i = 1; i <= 6; i++)
            {
                bool visible = playing;
                if (i == 6) visible = !playing;
                actions[i].gameObject.SetActive(visible);
            }
            if (!playing)
            {
                string panelName = "Panel_GameOver";
                reason.text = "고철을 회수하지 못했습니다. 다시 도전하세요!";
                if (game.Status == GameStatus.Won)
                {
                    panelName = "Panel_StageClear";
                    reason.text = "모든 고철을 수집하고 판매했습니다!";
                }
                resultPanel.sprite = FindSprite(panelName);
                resultScrap.text = game.Wallet.CarriedScrap.ToString();
                resultRevenue.text = game.Wallet.TotalRevenue.ToString("N0");
            }
        }

        private string HazardStatus()
        {
            string status = "";
            BoardPlayer player = session.World.Player.Board;
            if (player.IsEntangled) status = "철조망 " + player.EntangledSecondsRemaining.ToString("F1") + "초";
            if (session.Lanes.Artillery.Phase == LaneAttackPhase.Warning) status = AddWarning(status, "포격 경고!");
            if (session.Lanes.RailPhase == TrainPhase.Warning) status = AddWarning(status, "기차 접근!");
            foreach (LaneAttack attack in session.Lanes.Attacks)
            {
                if (attack.Phase != LaneAttackPhase.Warning) continue;
                switch (attack.Kind)
                {
                    case LaneAttackKind.TankSweep: status = AddWarning(status, "전차 접근!"); break;
                    case LaneAttackKind.TankShell: status = AddWarning(status, "전차 포격!"); break;
                    case LaneAttackKind.PatrolShot: status = AddWarning(status, "순찰 사격!"); break;
                }
            }
            return status;
        }

        private static string AddWarning(string status, string value)
        {
            if (status.Length == 0) return value;
            return status + " / " + value;
        }
    }
}
