using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Normalized board regions follow the reference layout on any CanvasScaler resolution.
// This canvas stays below card inspection and history overlays.
public sealed class BattleBoardUI : MonoBehaviour
{
    private BattleStateMachine battle;
    private Canvas board;
    private RectTransform root, enemyHand;
    private readonly TMP_Text[] playerSlots = new TMP_Text[4], enemySlots = new TMP_Text[4];
    private readonly System.Collections.Generic.List<GameObject> backs = new System.Collections.Generic.List<GameObject>();
    private TMP_Text handCount;
    private int previousCount = -1;
    private Sprite ring;

    public void Initialize(BattleStateMachine owner, Canvas canvas)
    {
        battle = owner; board = canvas;
        if (board == null) return;
        root = Rect("BattleBoardHUD", board.transform, Vector2.zero, Vector2.one);
        enemyHand = Rect("EnemyHandBacks", root, new Vector2(.015f,.795f), new Vector2(.335f,.965f));
        handCount = Text("EnemyHandCount", root, "", new Vector2(.02f,.755f), new Vector2(.23f,.79f));
        ring = MakeRing();
        BuildSlots(playerSlots, new Vector2(.02f,.035f), new Vector2(.23f,.26f), false);
        BuildSlots(enemySlots, new Vector2(.77f,.735f), new Vector2(.97f,.965f), true);
        PlaceExisting(battle.deckCountText, new Vector2(.865f,.31f), new Vector2(.985f,.37f));
        PlaceExisting(battle.enemyInfoText, new Vector2(.865f,.63f), new Vector2(.985f,.69f));
        var layout = battle.handLayout;
        if (layout != null && layout.handRoot != null)
        {
            var hand = layout.handRoot;
            var area = hand.parent as RectTransform;
            if (area != null && area.name == "HandArea")
            {
                area.SetParent(board.transform, false);
                Place(area, new Vector2(.66f,.035f), new Vector2(.98f,.21f));
                var background = area.GetComponent<Image>();
                if (background != null) { background.color = Color.clear; background.raycastTarget = false; }
                Place(hand, Vector2.zero, Vector2.one);
            }
            else
            {
                hand.SetParent(board.transform, false);
                Place(hand, new Vector2(.66f,.035f), new Vector2(.98f,.21f));
            }
            foreach (var mover in FindObjectsByType<HandRootMover>(FindObjectsInactive.Include))
                if (mover.handRoot == hand) mover.Rebase();
            layout.Rebuild();
        }
        Refresh();
    }

    private void BuildSlots(TMP_Text[] slots, Vector2 min, Vector2 max, bool enemy)
    {
        var group = Rect(enemy ? "EnemyPersistentEffects" : "PlayerPersistentEffects", root, min, max);
        for (int i=0; i<4; i++)
        {
            float x = (i%2)*.5f, y = (i/2)*.5f;
            var cell = Rect("EffectSlot"+i, group, new Vector2(x,y), new Vector2(x+.48f,y+.48f));
            var circle = Rect("Ring", cell, Vector2.zero, Vector2.one);
            var aspect = circle.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio = 1f;
            var image = circle.gameObject.AddComponent<Image>(); image.sprite = ring;
            image.color = new Color(.65f,.93f,1f,.9f); image.raycastTarget = false;
            slots[i] = Text("Status", circle, "", Vector2.one*.12f, Vector2.one*.88f);
        }
    }

    private void LateUpdate() { if (root != null) Refresh(); }

    private void Refresh()
    {
        int count = battle.EnemyHandCount;
        if (count != previousCount)
        {
            previousCount = count;
            while (backs.Count < count)
            {
                var card = Rect("HiddenCard", enemyHand, Vector2.zero, Vector2.one);
                var image = card.gameObject.AddComponent<Image>();
                image.sprite = battle.enemyCardBack;
                image.color = image.sprite != null ? Color.white : new Color(.065f,.16f,.29f,.98f);
                image.preserveAspect = true; image.raycastTarget = false;
                var border = card.gameObject.AddComponent<Outline>();
                border.effectColor = new Color(.4f,.9f,1f); border.effectDistance = Vector2.one*2;
                Text("BackMark", card, image.sprite == null ? "Q / i!" : "", new Vector2(.05f,.2f), new Vector2(.95f,.8f));
                backs.Add(card.gameObject);
            }
            for (int i=0; i<backs.Count; i++) backs[i].SetActive(i<count);
            handCount.text = $"あいての手札 {count}";
        }
        // Keep normal four-card size; overlap horizontally for larger hands.
        float width = enemyHand.rect.width, height = enemyHand.rect.height;
        float w = Mathf.Min(width/4.15f, height*.75f);
        float step = count <= 4 ? w+4f : Mathf.Max(0f,(width-w)/(count-1));
        for (int i=0; i<count; i++)
        {
            var rect = (RectTransform)backs[i].transform;
            rect.anchorMin = rect.anchorMax = Vector2.up; rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(w,w*4f/3f); rect.anchoredPosition = new Vector2(step*i,0);
        }
        SetSlots(playerSlots, battle.GetBoardEffects(false));
        SetSlots(enemySlots, battle.GetBoardEffects(true));
    }

    private static void SetSlots(TMP_Text[] slots, string[] values)
    {
        for (int i=0; i<slots.Length; i++)
        {
            slots[i].text = i<values.Length ? values[i] : "";
            slots[i].transform.parent.GetComponent<Image>().color = i<values.Length
                ? new Color(.5f,1f,1f) : new Color(.65f,.85f,1f,.5f);
        }
    }

    private void PlaceExisting(TMP_Text text, Vector2 min, Vector2 max)
    {
        if (text == null) return;
        text.transform.SetParent(board.transform,false); Place(text.rectTransform,min,max);
        text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = 36;
        text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false); Place(rect,min,max); return rect;
    }
    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin=min; rect.anchorMax=max; rect.pivot=Vector2.one*.5f;
        rect.offsetMin=rect.offsetMax=Vector2.zero; rect.localScale=Vector3.one;
    }
    private static TMP_Text Text(string name, Transform parent, string value, Vector2 min, Vector2 max)
    {
        var text = Rect(name,parent,min,max).gameObject.AddComponent<TextMeshProUGUI>();
        GameFonts.Apply(text); text.text=value; text.fontSize=26;
        text.enableAutoSizing=true; text.fontSizeMin=10; text.fontSizeMax=26;
        text.alignment=TextAlignmentOptions.Center; text.color=Color.white; text.raycastTarget=false;
        return text;
    }
    private static Sprite MakeRing()
    {
        const int size=128;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        var pixels=new Color[size*size];
        for(int y=0;y<size;y++) for(int x=0;x<size;x++)
        {
            var d=new Vector2(x-63.5f,y-63.5f); float r=d.magnitude;
            float a=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
            bool gap=Mathf.Abs(Mathf.DeltaAngle(a,45f))%90f<5f;
            pixels[y*size+x]= !gap && ((r>56&&r<61)||(r>49&&r<51)) ? Color.white:Color.clear;
        }
        texture.SetPixels(pixels); texture.Apply();
        return Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f);
    }
    private void OnDestroy()
    {
        if(root!=null) Destroy(root.gameObject);
        if(ring!=null) { Destroy(ring.texture); Destroy(ring); }
    }
}
