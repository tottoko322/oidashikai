using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BattleBoardChecks
{
    static int checks;
    static void Check(bool value,string message) { if(!value) throw new Exception(message); checks++; }
    static void Set(object o,string key,object value) => o.GetType().GetField(key,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,value);
    static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.SetParent(parent,false);
        r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;
    }
    static TMP_Text Text(string name,Transform parent,string value,Vector2 min,Vector2 max)
    {
        var t=Rect(name,parent,min,max).gameObject.AddComponent<TextMeshProUGUI>();GameFonts.Apply(t);
        t.text=value;t.fontSize=40;t.alignment=TextAlignmentOptions.Center;return t;
    }
    static Sprite Load(string path)
    {
        var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(path));
        return Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f);
    }
    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var host=new GameObject("Battle");host.SetActive(false);var b=host.AddComponent<BattleStateMachine>();
            var canvas=new GameObject("Board",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            var camera=new GameObject("Camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.05f,.15f,.3f);
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1200);
            var bg=Rect("Background",canvas.transform,Vector2.zero,Vector2.one).gameObject.AddComponent<Image>();bg.sprite=Load("../drive-audit/card-background.png");bg.raycastTarget=false;
            Text("Turn",canvas.transform,"Your Turn",new Vector2(0,.43f),new Vector2(.22f,.58f));
            Text("End",canvas.transform,"Turn End",new Vector2(.87f,.43f),new Vector2(1,.58f));
            b.playerHpText=Text("HP",canvas.transform,"10",new Vector2(.265f,.06f),new Vector2(.35f,.16f));
            b.enemyHpText=Text("EnemyHP",canvas.transform,"10",new Vector2(.65f,.84f),new Vector2(.735f,.94f));
            b.deckCountText=Text("Deck",canvas.transform,"山札 16",Vector2.zero,Vector2.one);
            b.enemyInfoText=Text("EnemyDeck",canvas.transform,"山札 16",Vector2.zero,Vector2.one);
            b.handLayout=host.AddComponent<HandLayoutController>();b.handManager=host.AddComponent<HandManager>();b.handLayout.handManager=b.handManager;
            b.handManager.handRoot=b.handLayout.handRoot=Rect("HandRoot",canvas.transform,Vector2.zero,Vector2.one);
            var prefab=Rect("CardPrefab",canvas.transform,Vector2.zero,Vector2.zero);prefab.anchorMin=prefab.anchorMax=Vector2.one*.5f;prefab.sizeDelta=new Vector2(300,400);
            var view=prefab.gameObject.AddComponent<CardView>();view.art=prefab.gameObject.AddComponent<Image>();
            b.handManager.cardPrefab=view;b.handManager.config=ScriptableObject.CreateInstance<GameConfig>();b.handManager.config.maxHand=8;
            var card=ScriptableObject.CreateInstance<CardData>();card.displayName="HIDDEN_SECRET";card.artwork=Load("Assets/image/Haishin.png");
            for(int i=0;i<4;i++)b.handManager.AddCard(card);
            prefab.gameObject.SetActive(false);
            var enemy=(EnemyBattleState)b.GetType().GetField("enemyState",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(b);
            for(int i=0;i<8;i++)enemy.hand.Add(card);
            Set(b,"initialPlayerMaxHP",10);Set(b,"initialEnemyMaxHP",10);
            Set(b,"pendingNextAttackMultiplier",2f);Set(b,"pendingNextDefenseMultiplier",2f);
            Set(b,"pendingSelfDamageNextPlayerTurnEnd",3);enemy.attackMultiplier=2;
            var ui=host.AddComponent<BattleBoardUI>();ui.Initialize(b,canvas);
            var refresh=typeof(BattleBoardUI).GetMethod("Refresh",BindingFlags.Instance|BindingFlags.NonPublic);
            Check(b.GetBoardEffects(false).Length==3,"three applied player effects");
            Check(b.GetBoardEffects(true).Length==1,"enemy public effects only");
            Check(!canvas.GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains("HIDDEN_SECRET")),"hidden hand names never exposed");
            foreach(var size in new[]{new Vector2Int(1920,1200),new Vector2Int(1920,1080),new Vector2Int(1280,800)})
            {
                var target=new RenderTexture(size.x,size.y,24);camera.targetTexture=target;
                camera.Render();Canvas.ForceUpdateCanvases();refresh.Invoke(ui,null);b.handLayout.Rebuild();Canvas.ForceUpdateCanvases();
                var root=canvas.transform.Find("BattleBoardHUD");
                Check(root.Find("EnemyHandBacks").Cast<Transform>().Count(t=>t.gameObject.activeSelf)==8,"eight visible backs "+size);
                Check(root.GetComponentsInChildren<Image>().All(i=>!i.raycastTarget),"HUD does not block input "+size);
                var slots=root.Find("PlayerPersistentEffects");
                var first=slots.GetChild(0).GetComponentInChildren<Image>().rectTransform;
                var second=slots.GetChild(1).GetComponentInChildren<Image>().rectTransform;
                var cornersA=new Vector3[4];var cornersB=new Vector3[4];first.GetWorldCorners(cornersA);second.GetWorldCorners(cornersB);
                Check(cornersA[2].x<=cornersB[0].x+.001f,"effect rings do not overlap "+size);
                Check(b.deckCountText.rectTransform.anchorMin.x>.8f,"deck counter is on right "+size);
                Check(b.handLayout.handRoot.anchorMin.x>.6f,"hand is lower right "+size);
                var handBounds=new Vector3[4];b.handLayout.handRoot.GetWorldCorners(handBounds);
                foreach(var v in b.handManager.handViews)
                {
                    var cardBounds=new Vector3[4];((RectTransform)v.transform).GetWorldCorners(cardBounds);
                    Check(cardBounds[0].x>=handBounds[0].x-.001f && cardBounds[2].x<=handBounds[2].x+.001f && cardBounds[0].y>=handBounds[0].y-.001f && cardBounds[2].y<=handBounds[2].y+.001f,"hand cards fit their region "+size);
                }
                camera.Render();var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();RenderTexture.active=null;
                File.WriteAllBytes("../board-preview-"+size.x+"x"+size.y+".png",image.EncodeToPNG());
                camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);
            }
            enemy.hand.Clear();refresh.Invoke(ui,null);
            Check(canvas.transform.Find("BattleBoardHUD/EnemyHandBacks").Cast<Transform>().All(t=>!t.gameObject.activeSelf),"zero hand removes all backs");
            Set(b,"pendingNextAttackMultiplier",1f);Set(b,"pendingNextDefenseMultiplier",1f);Set(b,"pendingSelfDamageNextPlayerTurnEnd",0);
            Check(b.GetBoardEffects(false).Length==0,"consumed effects disappear");
            File.WriteAllText("board-checks-result.txt",checks+" checks passed");EditorApplication.Exit(0);
        }
        catch(Exception e){File.WriteAllText("board-checks-result.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
