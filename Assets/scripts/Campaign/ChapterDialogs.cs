using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace NeonVeil
{
    public partial class ChapterUI
    {
        private RectTransform dialog;
        private GameObject previousSelection;
        private int binding = -1;
        private CanvasGroup dialogBlock;
        private bool priorInteraction;
        private Sprite panelSprite, buttonSprite;
        private Button optionButton;
        private Text optionHelp;
        private CampaignFlow Flow => game.GetComponent<CampaignFlow>();
        private static readonly string[] Reports = {
            "01   /   DEAD DISTRICT\n\nA final message survived in the street lamps. The district was still drawing power after evacuation. Someone routed the distress call through the freight network.",
            "02   /   SKYLINE TRANSIT\n\nRailwarden log 09. The last train came back empty. Its cargo manifest lists a single heartbeat, still ticking beneath the containment vault.",
            "03   /   OUTBREAK CORE\n\nThe silence lasts nine seconds. Then, one by one, the lights in the Dead District answer. The signal belongs to the survivors."
        };
        private Button AddButton(Transform parent,string label,float x,float y,float width,UnityAction action)
        {
            var go = new GameObject(label,typeof(RectTransform),typeof(Image),typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.anchoredPosition = new Vector2(x,y);
            rect.sizeDelta = new Vector2(width,40);
            var bg = go.GetComponent<Image>();
            bg.sprite = buttonSprite;
            bg.color = buttonSprite == null ? new Color(.08f,.26f,.33f,1) : Color.white;
            var b = go.GetComponent<Button>();
            b.targetGraphic = bg;
            var colors = b.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1.3f,1.7f,1.75f);
            b.colors = colors;
            b.onClick.AddListener(action);
            Label(rect,label,0,width-10,35,17);
            return b;
        }
        private Text Label(Transform parent,string text,float y,float width,float height,int size)
        {
            var t = new GameObject("Caption",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent,false);
            t.font = resultLabel.font; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(.86f,.97f,1); t.text = text; t.raycastTarget = false;
            t.rectTransform.anchoredPosition = new Vector2(0,y);
            t.rectTransform.sizeDelta = new Vector2(width,height);
            return t;
        }
        private void SetupExtras()
        {
            if (game == null || Flow == null || resultLabel == null) return;
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
                if (button.name == "Resume")
                {
                    buttonSprite = button.image?.sprite;
                    panelSprite = button.transform.parent.GetComponent<Image>()?.sprite;
                }
            foreach(var b in buttons)
            {
                var card = b.transform.parent;
                if (b.name=="Pause music toggle" && card.name=="Pause card")
                {
                    b.gameObject.SetActive(false);
                    AddButton(card,"Retry checkpoint",0,-156,334,game.RespawnAtCheckpoint);
                }
                if (b.name=="Back" && card.name=="Settings card")
                {
                    b.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140,-222);
                    b.GetComponent<RectTransform>().sizeDelta = new Vector2(250,44);
                    AddButton(card,"Controls & display",140,-222,250,ShowControls);
                }
                if (b.name=="Back" && card.name=="Chapter select card")
                {
                    b.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140,-280);
                    AddButton(card,"Records & duels",140,-280,240,ShowRecords);
                }
            }
        }
        private void OpenDialog(string title)
        {
            if (dialog != null) Dismiss();
            previousSelection = EventSystem.current?.currentSelectedGameObject;
            // Keep keyboard navigation within the modal, including when the pause screen is visible behind it.
            dialogBlock = GetComponent<CanvasGroup>();
            if (dialogBlock == null) dialogBlock = gameObject.AddComponent<CanvasGroup>();
            priorInteraction = dialogBlock.interactable;
            dialogBlock.interactable = false;
            var shade = new GameObject("Dialog backdrop",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            shade.transform.SetParent(transform,false);
            shade.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            shade.rectTransform.anchorMin = Vector2.zero; shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.color = new Color(.006f,.023f,.05f,.88f);
            dialog = (RectTransform)new GameObject("Signal console",typeof(RectTransform),typeof(Image)).transform;
            dialog.SetParent(shade.transform,false);
            dialog.sizeDelta = new Vector2(710,484);
            dialog.GetComponent<Image>().sprite = panelSprite;
            if (panelSprite == null) dialog.GetComponent<Image>().color = new Color(.025f,.075f,.11f,1);
            Label(dialog,title,175,585,48,22).color = new Color(.2f,.93f,1);
            var back = AddButton(dialog,game.State == ChapterGame.GameState.Complete ? "Continue" : "Back",0,-177,200,Dismiss);
            EventSystem.current?.SetSelectedGameObject(back.gameObject);
            UpdateDialog();
        }
        private void Dismiss()
        {
            binding = -1;
            if (dialog == null) return;
            if (dialogBlock != null) dialogBlock.interactable = priorInteraction;
            dialog.parent.gameObject.SetActive(false);
            Destroy(dialog.parent.gameObject);
            dialog = null;
            if (previousSelection != null && previousSelection.activeInHierarchy)
                EventSystem.current?.SetSelectedGameObject(previousSelection);
        }
        private void UpdateDialog()
        {
            if (dialog == null) return;
            var size = ((RectTransform)transform).rect.size;
            dialog.localScale = Vector3.one * Mathf.Min(1f,size.x/730f,size.y/504f);
            if (binding < 0 || Keyboard.current == null) return;
            foreach(var k in Keyboard.current.allKeys)
            {
                if (!k.wasPressedThisFrame || k.keyCode==Key.Escape) continue;
                if (!PlayOptions.Bind(binding,k.keyCode == Key.Backspace ? Key.None : k.keyCode))
                { optionHelp.text = "Choose an unused letter. A, D, E and Q are reserved."; return; }
                optionButton.GetComponentInChildren<Text>().text = PlayOptions.Describe(binding);
                binding = -1;
                optionHelp.text = "Saved. The original controls also work.";
                break;
            }
        }
        private void ShowControls()
        {
            OpenDialog("CONTROLS   /   DISPLAY");
            optionHelp = Label(dialog,"Choose an action to assign an extra letter key. Backspace clears it.",132,584,40,16);
            for (int i=0;i<6;i++)
            {
                int index = i;
                Button btn = null;
                btn = AddButton(dialog,PlayOptions.Describe(i),i%2==0?-148:148,88-52*(i/2),278,()=>{
                    binding = index; optionButton = btn;
                    optionHelp.text = "Press an unused letter for " + PlayOptions.Actions[index] + ".";
                });
            }
            AddButton(dialog,"Reduced motion   " + (PlayOptions.QuietMotion?"ON":"OFF"),-148,-66,278,()=>{PlayOptions.Toggle(true);ShowControls();});
            AddButton(dialog,"Larger HUD   " + (PlayOptions.Large?"ON":"OFF"),148,-66,278,()=>{PlayOptions.Toggle(false);ShowControls();});
            AddButton(dialog,"Screen effects   " + (PlayOptions.ScreenEffects?"ON":"OFF"),0,-116,278,()=>{PlayOptions.ToggleScreenEffects();ShowControls();});
        }
        public void ConfirmRestart()
        {
            OpenDialog("RESTART THIS CHAPTER?");
            Label(dialog,"Starting over will replace your checkpoint for this chapter.\nChoose Back to keep your progress.",65,640,110,19);
            AddButton(dialog,"Restart chapter",0,-55,265,()=>{Dismiss();game.RestartConfirmed();});
        }
        private void ShowRecords()
        {
            OpenDialog("CHAPTER RECORDS");
            for (int i=0;i<3;i++)
            {
                int index=i;
                int sec=Mathf.FloorToInt(CampaignProgress.Best(i));
                var title = Label(dialog,$"{i+1:00}     {CampaignProgress.Rank(CampaignProgress.BestScore(i))}     "+(sec>0?$"{sec/60:00}:{sec%60:00}":"--:--"),108-i*80,194,42,19);
                title.rectTransform.anchoredPosition += Vector2.left*220;
                bool unlocked = CampaignProgress.Archive(i);
                AddButton(dialog,unlocked?"Read file":"File locked",-5,108-i*80,175,()=>{
                    OpenDialog("RECOVERED TRANSMISSION");
                    Label(dialog,Reports[index],16,580,240,21);
                }).interactable = unlocked;
                if (i>0) AddButton(dialog,"Boss practice",212,108-i*80,185,()=>Flow.Duel(index)).interactable =
                    CampaignProgress.IsCompleted(Flow.Campaign,i);
            }
            Label(dialog,"Rank up for a deathless run, all cells, and finishing within " +
                $"{CampaignProgress.TargetMinutes(0)} / {CampaignProgress.TargetMinutes(1)} / {CampaignProgress.TargetMinutes(2)} min. All cells unlock a file.",-88,640,34,13);
            AddButton(dialog,"Suit upgrades",-215,-130,200,ShowUpgrades);
            AddButton(dialog,"Data logs",0,-130,200,ShowLogs);
            int rushBest = Mathf.FloorToInt(CampaignFlow.BestBossRush);
            AddButton(dialog,rushBest > 0 ? $"Boss rush  {rushBest/60}:{rushBest%60:00}" : "Boss rush",215,-130,200,Flow.StartBossRush)
                .interactable = Flow.BossRushUnlocked;
        }
        private void ShowUpgrades()
        {
            OpenDialog("SUIT UPGRADES");
            Label(dialog,$"ENERGY CELLS AVAILABLE   {SuitUpgrades.Available}\nYour best cell count in each chapter funds upgrades. They apply when a chapter starts.",118,620,52,15);
            for (int i=0;i<3;i++)
            {
                var kind = (SuitUpgrades.Kind)i;
                int level = SuitUpgrades.Level(kind), cost = SuitUpgrades.NextCost(kind);
                var name = Label(dialog,$"{SuitUpgrades.Names[i]}   LV {level}/{SuitUpgrades.MaxLevel}\n{SuitUpgrades.Effects[i]}",58-i*70,400,52,15);
                name.alignment = TextAnchor.MiddleLeft;
                name.rectTransform.anchoredPosition += Vector2.left*95;
                AddButton(dialog,cost < 0 ? "Maxed" : $"Install  {cost} cells",215,58-i*70,200,()=>{
                    if (SuitUpgrades.TryBuy(kind)) { NeonAudio.Instance?.Play(NeonAudio.Cue.Collect); ShowUpgrades(); }
                }).interactable = cost > 0 && SuitUpgrades.Available >= cost;
            }
        }
        private void ShowLogs()
        {
            OpenDialog("RECOVERED DATA LOGS");
            for (int i=0;i<StoryLogs.All.Length;i++)
            {
                int id=i;
                var entry = StoryLogs.All[i];
                bool found = StoryLogs.IsFound(i);
                int column = entry.Chapter, row = i % StoryLogs.PerChapter;
                AddButton(dialog,found ? entry.Title : $"{column+1:00} / signal lost",-215+column*215,100-row*62,205,()=>{
                    OpenDialog(entry.Title);
                    Label(dialog,entry.Text,20,580,220,21);
                }).interactable = found;
            }
            Label(dialog,"Data logs are hidden terminals in each chapter. Once found they stay found.",-110,620,30,14);
        }
        private void Epilogue()
        {
            OpenDialog("NEON VEIL   /   LAST SIGNAL");
            Label(dialog,"The core falls silent. Across Veyra-9, the evacuation lights turn green.\n\nSubject 09 steps aboard the last train. For the first time since waking, he can hear voices on the other end of the line.",46,575,200,20);
            Label(dialog,"NEON VEIL     /     Marc Farah", -110,550,42,18).color = new Color(.35f,.9f,1);
        }
    }
}
