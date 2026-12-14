using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Taxi
{
    public sealed class CityHud : MonoBehaviour
    {
        static readonly Color32 Navy = new Color32(12, 26, 48, 248);
        static readonly Color32 Panel = new Color32(30, 53, 81, 255);
        static readonly Color32 Yellow = new Color32(255, 197, 31, 255);
        static readonly Color32 Slate = new Color32(178, 202, 226, 255);
        static readonly string[] Tr = {"Hazır", "Yolcuya gidiyor", "Yolcu biniyor", "Yolculuk", "Yolcu iniyor"};
        static readonly string[] En = {"Ready", "To pickup", "Boarding", "On trip", "Arriving"};
        public RectTransform safe;
        public Text wallet, status, stats, mission, upgrade, language, focus, notice, summary, close;
        public Button claimButton, upgradeButton, languageButton, focusButton, closeButton;
        public GameObject popup;
        Rect lastSafe;
        int width, height;

        static RectTransform RectChild(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x,y);
            rect.anchorMax = new Vector2(x+w,y+h);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static RectTransform Card(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            var rect = RectChild(parent,name,x,y,w,h);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        static Text Label(Transform parent, string name, Color color, int size,
            float x=0, float y=0, float w=1, float h=1, TextAnchor align=TextAnchor.MiddleCenter)
        {
            var text = RectChild(parent,name,x,y,w,h).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.color = color;
            text.fontStyle = FontStyle.Bold;
            text.alignment = align;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.raycastTarget = false;
            return text;
        }

        static Button ActionCard(Transform parent, string name, bool primary,
            float x, float y, float w, float h, out Text caption)
        {
            var rect = Card(parent,name,primary ? Yellow : Panel,x,y,w,h);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            caption = Label(rect,"Caption",primary ? Navy : Color.white,34,.04f,.05f,.92f,.9f);
            return button;
        }

        public static CityHud Create()
        {
            var canvas = new GameObject("Mobile HUD",typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(720, 1440);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var hud = canvas.gameObject.AddComponent<CityHud>();
            hud.safe = RectChild(canvas.transform,"Safe area",0,0,1,1);
            var top = Card(hud.safe,"Company",Navy,0,.855f,1,.145f);
            Label(top,"Brand",Yellow,28,.05f,.64f,.65f,.25f,TextAnchor.MiddleLeft).text = "TAXI  /  EMPIRE";
            hud.wallet = Label(top,"Cash",Color.white,60,.05f,.11f,.72f,.52f,TextAnchor.MiddleLeft);
            hud.languageButton = ActionCard(top,"Language",false,.78f,.24f,.17f,.52f,out hud.language);
            hud.focusButton = ActionCard(hud.safe,"View",false,.68f,.774f,.28f,.065f,out hud.focus);
            hud.notice = Label(Card(hud.safe,"Updates",Navy,.04f,.774f,.61f,.065f),"Message",Yellow,28,.04f,0,.92f,1);
            var bottom = Card(hud.safe,"Dispatch",Navy,0,0,1,.235f);
            hud.status = Label(bottom,"Service",Color.white,36,.05f,.70f,.9f,.22f,TextAnchor.MiddleLeft);
            hud.stats = Label(bottom,"Stats",Slate,27,.05f,.49f,.9f,.2f,TextAnchor.MiddleLeft);
            hud.claimButton = ActionCard(bottom,"Mission",false,.05f,.09f,.4f,.32f,out hud.mission);
            hud.upgradeButton = ActionCard(bottom,"Upgrade",true,.48f,.09f,.47f,.32f,out hud.upgrade);
            hud.popup = Card(hud.safe,"Offline report",Navy,.07f,.36f,.86f,.29f).gameObject;
            hud.summary = Label(hud.popup.transform,"Profit",Color.white,42,.06f,.45f,.88f,.45f);
            hud.closeButton = ActionCard(hud.popup.transform,"Continue",true,.15f,.1f,.7f,.26f,out hud.close);
            hud.popup.SetActive(false);
            return hud;
        }

        public void EnableTouch()
        {
            if (EventSystem.current) return;
            var events = new GameObject("Touch",typeof(EventSystem));
            events.transform.SetParent(transform);
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }

        void Update()
        {
            var area = Screen.safeArea;
            if (lastSafe == area && width == Screen.width && height == Screen.height) return;
            lastSafe = area;
            width = Screen.width;
            height = Screen.height;
            if (width <= 0 || height <= 0) return;
            safe.anchorMin = new Vector2(area.xMin/width,area.yMin/height);
            safe.anchorMax = new Vector2(area.xMax/width,area.yMax/height);
        }

        static string Money(long n) => (n / 100m).ToString("N2") + " TL";

        public void OfflineReport(long amount, bool english)
        {
            if (amount <= 0) return;
            summary.text = (english ? "Offline profit" : "Çevrimdışı kazanç") + "\n+" + Money(amount);
            close.text = english ? "Continue" : "Devam";
            popup.SetActive(true);
        }

        public void Render(Dispatch sim, bool following, string message, long minute, int bonus)
        {
            var d = sim.Data;
            bool en = d.english;
            wallet.text = Money(d.cash);
            status.text = d.driver + "  /  " + (en ? "Rank " : "Seviye ") + sim.DriverRank + "   •   " + (en ? En : Tr)[(int)d.phase];
            stats.text = d.trips + (en ? " rides   •   " : " sefer   •   ") + d.queue.Count +
                (en ? " waiting   •   " : " bekliyor   •   ") + Money(minute) + (en ? "/min" : "/dk");
            language.text = en ? "TR" : "EN";
            focus.text = following ? (en ? "City" : "Şehir") : (en ? "Follow" : "Takip");
            claimButton.interactable = !d.claimed && d.trips >= 3;
            mission.text = d.claimed ? (en ? "Completed" : "Tamamlandı") :
                d.trips >= 3 ? (en ? "Claim " : "Al ") + Money(bonus) :
                (en ? "First rides" : "İlk seferler") + "\n" + d.trips + " / 3";
            upgradeButton.interactable = d.level < 10 && d.cash >= sim.Price;
            upgrade.text = d.level == 10 ? (en ? "Max level" : "Son seviye") :
                (en ? "Upgrade " : "Geliştir ") + d.level + " → " + (d.level+1) + "\n" + Money(sim.Price);
            notice.text = message ?? (d.trips == 0 ? (en ? "Auto dispatch is on" : "Otomatik atama açık") :
                (en ? "Harbour  /  Taxi " : "İskele  /  Taksi ") + d.level);
        }
    }
}
