using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame : MonoBehaviour
    {
        public bool home;
        public bool menu;
        [Range(1,5)] public int chapter=1;
        public ReforgeArtCatalog art;
        public static bool TestMode;
        [Header("完整可编辑预制体：子物体负责布局，脚本负责交互")]
        public bool editablePrefab;
        public RectTransform worldViewport;
        public ReforgeNavigation navigation;
        public ReforgeRoadJourney roadJourney;
        public ReforgeFarmYard farmYard;
        public Vector2 mapDimensions=new Vector2(1920,1080);
        public Vector2 playerStart=new Vector2(960,-870);
        public ReforgeState State { get; private set; }
        public RectTransform DesignRoot { get; private set; }
        public ReforgeWalker Walker { get; private set; }
        private RectTransform world, rail, worldDetails, overlay, content;
        private Text notice, objective, progressText;
        private string screen="";
        private float noticeAt = -100;
        public bool HasOpenOverlay => overlay != null || (roadJourney!=null&&roadJourney.FieldGuideOpen);
        public float NoticeAge => Time.unscaledTime - noticeAt;
        private int detail;
        private int selected=-1;
        private int hintLevel;
        private readonly List<int> trace=new List<int>();
        private readonly List<Hotspot> hotspots=new List<Hotspot>();
        private AudioSource sounds;
        private AudioClip woodSound, bellSound;
        private bool finishing;
        private string afterNaming="Select";
        private struct Hotspot { public Vector2 point; public Action action; public string title; }
        private string SaveKey => "Reforge.v1.chapter."+chapter;

        private void Start()
        {
            U.Baking=false;U.Begin();
            Screen.orientation=ScreenOrientation.LandscapeLeft; Screen.autorotateToLandscapeLeft=Screen.autorotateToLandscapeRight=true;
            Screen.autorotateToPortrait=Screen.autorotateToPortraitUpsideDown=false;Application.targetFrameRate=60;
            if(art==null)art=Resources.Load<ReforgeArtCatalog>("Reforge/Catalog");
            if(art==null){Debug.LogError("缺少重制美术目录，请运行尘封砖语/重制/安装与验证。");return;}
            U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;
            if(EventSystem.current==null)new GameObject("交互事件",typeof(EventSystem),typeof(StandaloneInputModule));
            if(Camera.main==null){var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.GetComponent<Camera>().backgroundColor=U.Ink;camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;}
            BuildShell();BuildAudio();
            if(home)BuildHome();else if(menu)BuildSelection();else{LoadState();BuildChapter();}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-reforge-qa")>=0)gameObject.AddComponent<ReforgePlaythrough>();
        }

        private void BuildShell()
        {
            Transform existing=transform.Find("重制画卷界面");GameObject canvas;
            if(existing!=null)canvas=existing.gameObject;else{if(Application.isPlaying)throw new InvalidOperationException("请先安装完整可编辑预制体。");canvas=new GameObject("重制画卷界面",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.transform.SetParent(transform,false);}
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var bg=U.Panel(canvas.transform,"全屏纸底",0,0,1920,1080,U.Paper);bg.rectTransform.anchorMin=Vector2.zero;bg.rectTransform.anchorMax=Vector2.one;bg.rectTransform.offsetMin=bg.rectTransform.offsetMax=Vector2.zero;
            var safe=U.Rect(canvas.transform,"安全区",0,0,1920,1080);safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;U.Component<ReforgeSafeArea>(safe.gameObject);
            DesignRoot=U.Rect(safe,"画卷",0,0,1920,1080);DesignRoot.pivot=new Vector2(.5f,.5f);DesignRoot.anchorMin=DesignRoot.anchorMax=new Vector2(.5f,.5f);DesignRoot.anchoredPosition=Vector2.zero;
            U.Component<ReforgeDesignFit>(DesignRoot.gameObject);
            if (UsesCompactHUD)
            {
                var feedback = DesignRoot.Find("即时反馈");
                if (feedback != null) notice = feedback.GetComponent<Text>();
                else
                {
                    notice = new GameObject("即时反馈", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                    notice.transform.SetParent(DesignRoot, false);
                    notice.font = art.bodyFont;
                    notice.fontSize = 24;
                    notice.color = U.Ink;
                    notice.raycastTarget = false;
                    notice.alignment = TextAnchor.MiddleCenter;
                    notice.rectTransform.sizeDelta = new Vector2(1140, 68);
                    notice.rectTransform.anchoredPosition = new Vector2(0, -475);
                }
                return;
            }
            U.Panel(DesignRoot,"全屏顶栏底",0,0,1920,175,U.Paper);U.Panel(DesignRoot,"全屏底栏底",0,918,1920,162,U.Paper);
            U.Text(DesignRoot,"题签","尘封砖语",40,18,600,65,46,U.Ink,true);
            U.Line(DesignRoot,new Vector2(40,125),new Vector2(1880,125),U.LineColor,2);
            notice=U.Text(DesignRoot,"即时反馈","",400,1020,790,50,22,U.Ink);
        }

        private void BuildAudio()
        {
            sounds=GetComponent<AudioSource>();if(sounds==null)sounds=gameObject.AddComponent<AudioSource>();sounds.playOnAwake=false;
            woodSound=Tone("木轮",310,.22f,false);bellSound=Tone("铃音",990,.8f,true);
        }
        private static AudioClip Tone(string title,float hz,float seconds,bool bell)
        {
            const int sampleRate=22050;int n=(int)(sampleRate*seconds);float[] data=new float[n];
            for(int i=0;i<n;i++){float t=i/(float)sampleRate;float wave=Mathf.Sin(2*Mathf.PI*hz*t)+(bell?.35f:.2f)*Mathf.Sin(2*Mathf.PI*hz*(bell?2.76f:1.52f)*t);data[i]=wave*Mathf.Exp(-t*(bell?5:28))*.22f;}
            AudioClip clip=AudioClip.Create(title,n,1,sampleRate,false);clip.SetData(data,0);return clip;
        }
        private void Sound(bool bell=false){var data=DataSystem.instance;if(sounds!=null&&(data==null||data.GetSettingsSFX()))sounds.PlayOneShot(bell?bellSound:woodSound,data!=null?data.GetSettingsSoundVolume()*data.GetSettingsVolume():.7f);}
        private void OnDestroy(){if(woodSound!=null)Destroy(woodSound);if(bellSound!=null)Destroy(bellSound);}

        public void LoadState()
        {
            State=ReforgeRules.Create(chapter);
            if(TestMode)return;
            string json=SaveManager.Instance.GetString(SaveKey,"");
            if(!string.IsNullOrEmpty(json))try{var loaded=JsonUtility.FromJson<ReforgeState>(json);if(ReforgeRules.IsValid(loaded)&&loaded.chapter==chapter)State=loaded;}catch(Exception e){Debug.LogWarning("重制进度暂未恢复："+e.Message);}
            if(chapter==1)ReforgeWaterNetwork.Ensure(State);
            if(chapter==2&&!State.done[0])
                for(int i=0;i<ReforgeRules.SmokeBoardCount;i++)State.values[ReforgeRules.SmokeBoardStart+i]=ReforgeRules.SmokeScreenshotLayout[i];
            SaveManager.Instance.SetString("Game.ResumeScene","Level"+chapter);SaveManager.Instance.SetInt("Game.Started",1);SaveManager.Instance.Save();
        }
        public void RestartRoadRun()
        {
            if(chapter!=3)return;
            bool egg=State!=null&&State.egg;
            State=ReforgeRules.Create(3);State.egg=egg;
            Close();Save();DrawWorldDetails();RefreshRail();
            if(roadJourney!=null)roadJourney.Show(0);
        }
        private void Save()
        {
            if(TestMode)return;
            SaveManager.Instance.SetString(SaveKey,JsonUtility.ToJson(State));SaveManager.Instance.Save();
        }
        public ReforgeResult Act(string action,int value=0,int[] payload=null,bool redraw=true)
        {
            bool wasEgg=State.egg;
            ReforgeResult r=ReforgeRules.Apply(State,action,value,payload);
            if(!r.success&&r.changed&&action!="road.choose")State.mistakes++;
            if(r.changed)Save();
            if(!wasEgg&&State.egg&&!TestMode&&DataSystem.instance!=null)DataSystem.instance.UnlockBrick(ReforgeRules.EggIds[chapter-1]);
            Toast(r.message);if(chapter!=3)Sound(r.success);
            RefreshRail();DrawWorldDetails();
            if(redraw&&overlay!=null)RenderOverlay();return r;
        }
        public void Toast(string text){if(chapter==3&&!home&&!menu){if(notice!=null)notice.text="";return;}noticeAt=Time.unscaledTime;if(notice!=null)notice.text=text;}
        private void Update()
        {
            if(roadJourney!=null&&roadJourney.Ended){if(Walker!=null)Walker.blocked=true;return;}
            if(Input.GetKeyDown(KeyCode.Escape)&&roadJourney!=null&&roadJourney.FieldGuideOpen){roadJourney.CloseFieldGuide();return;}
            if(Input.GetKeyDown(KeyCode.Escape)){if(overlay!=null)Close();else if(!home&&!menu)Open(UsesCompactHUD ? "settings" : "pause");}
            if(Walker!=null&&!Walker.blocked&&Input.GetKeyDown(KeyCode.E)) InteractNearby();
            if(Walker!=null)Walker.blocked=overlay!=null||ReforgeTestBench.IsOpen||(roadJourney!=null&&roadJourney.BlocksGameplay);
        }

        public void InteractNearby()
        {
            if (Walker == null || Walker.blocked) return;
            if (chapter == 2 && kitchenScene != null) { kitchenScene.InteractNearby(); return; }
            if (chapter == 3 && roadJourney != null && roadJourney.TryInteract()) return;
            Hotspot? nearest = null; float distance = 210;
            foreach (var h in hotspots) { float d = Vector2.Distance(Walker.Position, h.point); if (d < distance) { distance = d; nearest = h; } }
            if (nearest.HasValue) nearest.Value.action();
        }

        private void BuildHome()
        {
            U.Text(DesignRoot,"副题","在残缺的砖画里，找回生活的声音",45,80,1000,36,25,U.Muted);
            U.Art(DesignRoot,"完整生活画卷",art.mainBricks[4],650,165,1180,700);
            U.Text(DesignRoot,"首页标题","一砖一世界\n一笔一生息",70,220,600,200,64,U.Ink,true);
            U.Text(DesignRoot,"首页引言","循水复耕，依礼开宴。\n沿驿路送达家书，观四神重定星辰。\n最后，护送墓主车马穿过险阻，抵达宅院。",75,470,550,180,29,U.Muted);
            U.Button(DesignRoot,"HomeContinue","继续旅程",80,700,450,76,Continue,true,32);
            U.Button(DesignRoot,"HomeSelect","进入画卷",80,795,210,70,()=>EnterJourney("Select"));
            U.Button(DesignRoot,"HomeCollection","画像砖录",310,795,220,70,()=>Open("collection"));
            U.Button(DesignRoot,"HomeSettings","声音设置",80,885,210,65,()=>Open("settings"));
            U.Button(DesignRoot,"HomeNew","开始新旅程",310,885,220,65,()=>Open("newgame"));
            var completedLabel=U.Text(DesignRoot,"全篇完成","五幅主砖已恢复 · 可继续寻找未发现的彩蛋",900,910,900,50,29,U.Rust);completedLabel.gameObject.SetActive(!U.Baking&&!TestMode&&SaveManager.Instance.GetInt("Reforge.CampaignCompleted",0)==1);
        }
        private void Continue()
        {
            string destination=SaveManager.Instance.GetString("Game.ResumeScene","Select");
            if(destination!="Select"&&destination!="Start"&&destination!="Level1"&&destination!="Level2"&&destination!="Level3"&&destination!="Level4"&&destination!="Level5")destination="Select";
            EnterJourney(destination=="Start"?"Select":destination);
        }
        private void EnterJourney(string destination)
        {
            if(!TestMode&&DataSystem.instance!=null&&!DataSystem.instance.HasSavedPlayerName()){afterNaming=destination;Open("name");return;}LoadScene(destination);
        }
        private void BuildSelection()
        {
            U.Text(DesignRoot,"章节副题","五幅砖画，五种解法。已走过的画卷仍可重访。",45,80,1300,35,25,U.Muted);
            U.Button(DesignRoot,"SelectionHome","返回主页",1630,38,245,65,()=>LoadScene("Index"));
            string[] subtitles={"转动画片，恢复水路与春耕","查验器物，让宴席重新开始","循迹辨路，护送驿使走出迷途","校准方位，接续四方星轨","护送车马穿过泥地和窄桥，抵达宅院"};
            for(int i=0;i<5;i++){
                int index=i;float x=55+i*367;bool unlocked=TestMode||i==0||(DataSystem.instance!=null&&DataSystem.instance.IsLevelUnlocked(i+1));
                U.Panel(DesignRoot,"ChapterCard"+i,x,205,340,675,new Color(.94f,.84f,.65f));U.Outline(DesignRoot,x,205,340,675,U.LineColor,2);
                U.Art(DesignRoot,"ChapterArt"+i,art.mainBricks[i],x+15,220,310,270);
                U.Text(DesignRoot,"ChapterNumber"+i,"第 "+(i+1)+" 砖",x+24,510,290,44,26,U.Rust);
                U.Text(DesignRoot,"ChapterTitle"+i,ReforgeRules.Titles[i],x+24,565,290,100,38,U.Ink,true);
                U.Text(DesignRoot,"ChapterPitch"+i,subtitles[i],x+24,680,290,85,25,U.Muted);
                var b=U.Button(DesignRoot,"ChapterEnter"+(i+1),unlocked?"进入画卷":"前一砖完成后开启",x+20,790,300,66,()=>LoadScene("Level"+(index+1)),unlocked,25);b.interactable=unlocked;
            }
            U.Button(DesignRoot,"SelectionCollection","查看画像砖录",760,920,400,65,()=>Open("collection"));
        }
        private void LoadScene(string name)
        { if(!Application.CanStreamedLevelBeLoaded(name)){Toast("场景尚未安装，请运行重制安装工具。");return;}Time.timeScale=1;SceneManager.LoadScene(name); }

        private bool UsesCompactHUD => !U.Baking && !home && !menu && DesignRoot.Find("简洁探索界面") != null;

        private void BuildChapter()
        {
            if (!UsesCompactHUD)
            {
                U.Text(DesignRoot,"章节名","第 "+chapter+" 砖  /  "+ReforgeRules.Titles[chapter-1],310,32,1130,65,37,U.Ink,true);
            U.Button(DesignRoot,"ChapterJournal","手记",1460,35,180,65,()=>Open("journal"));U.Button(DesignRoot,"ChapterPause","暂歇",1660,35,210,65,()=>Open("pause"));
            }
            if(chapter==2&&!U.Baking){BuildKitchenChapter();return;}
            worldViewport=U.Rect(DesignRoot,"全屏世界视口",0,0,1920,1080);U.Component<RectMask2D>(worldViewport.gameObject);worldViewport.SetAsFirstSibling();
            Vector2 size=mapDimensions;
            world=U.Rect(worldViewport,"可编辑世界地图",0,0,size.x,size.y);
            navigation=U.Component<ReforgeNavigation>(world.gameObject);navigation.mapSize=size;
            Vector2 paintedSize=size;
            var bg=U.Art(world,"场景背景",art.backgrounds[chapter-1],0,0,paintedSize.x,paintedSize.y,false);bg.raycastTarget=true;U.Component<ReforgeWorldClick>(bg.gameObject);
            worldDetails=U.Rect(world,"场景状态与调查点",0,0,size.x,size.y);
            U.Component<ReforgeCoordinateSpace>(worldDetails.gameObject).scale=new Vector2(paintedSize.x/1275f,paintedSize.y/850f);
            var player=U.Art(world,"重绘主角",art.idle[0],chapter==1?playerStart.x:560,chapter==1?-playerStart.y:620,135,180);player.rectTransform.pivot=new Vector2(.5f,0);
            if(U.Baking)player.rectTransform.anchoredPosition=playerStart;
            Walker=U.Component<ReforgeWalker>(player.gameObject);Walker.area=world;Walker.picture=player;Walker.art=art;
            Walker.navigation=navigation;
            bg.GetComponent<ReforgeWorldClick>().walker=Walker;
            if(chapter==3){Image companion=U.Art(world,"同行驿使",art.actors[2],960,840,260,180);companion.rectTransform.pivot=new Vector2(.5f,0);Walker.companion=companion;var courier=companion.GetComponent<ReforgeCourierIdle>();if(courier==null)courier=companion.gameObject.AddComponent<ReforgeCourierIdle>();courier.Bind(Walker,art);roadJourney=U.Component<ReforgeRoadJourney>(world.gameObject);roadJourney.game=this;roadJourney.walker=Walker;roadJourney.navigation=navigation;Walker.journey=roadJourney;roadJourney.Show(State.node);}
            var follow=U.Component<ReforgeMapCamera>(worldViewport.gameObject);follow.map=world;follow.viewport=worldViewport;follow.player=Walker;
            BuildExplorationRail();
            BuildTouchControls();DrawWorldDetails();RefreshRail();Toast(Opening());

            navigation.RefreshRegions();if(!U.Baking){Walker.Teleport(Walker.Position);if(chapter==1&&farmYard==null)farmYard=GetComponentInChildren<ReforgeFarmYard>(true);if(farmYard!=null)farmYard.Bind(this);}
        }
        private void BuildExplorationRail()
        {
            if (UsesCompactHUD) return;
            rail=U.Rect(DesignRoot,"全屏浮动操作栏",0,0,1920,1080);
            objective=U.Text(rail,"当前目标","",270,112,1350,75,26,U.Ink);
            progressText=U.Text(rail,"恢复进度","",1450,115,430,45,23,U.Rust);
            U.Button(rail,"RailHint","提示",1250,940,140,65,()=>Open("hint"));U.Button(rail,"RailEvidence","证据",1410,940,140,65,()=>Open("journal"));
            U.Button(rail,"RailMainPuzzle","机关",1570,940,150,65,OpenMain,true,27);
            U.Button(rail,"RailSecret","彩蛋",1250,1020,140,50,()=>Open("secret"));
            if(chapter!=5)U.Button(rail,"RailRestore","拼图修复",1410,1020,310,50,()=>Open("restore"));
            U.Button(rail,"WorldMap","全景地图",930,940,280,65,()=>Open("map"));
            if(chapter==3){U.Button(rail,"RoadObserveQuick","观察路边",370,940,240,65,()=>Open("roadclue"));U.Button(rail,"RoadMapQuick","对照残图",640,940,240,65,()=>Open("roadmap"));}
        }
        private void BuildTouchControls()
        {
            if (UsesCompactHUD) return;
            Vector2[] d={Vector2.left,Vector2.down,Vector2.up,Vector2.right};string[] names={"←","↓","↑","→"};
            for(int i=0;i<4;i++){var b=U.Button(DesignRoot,"Move"+i,names[i],25+i*85,930,78,78,null,false,32);var hold=U.Component<ReforgeHold>(b.gameObject);hold.direction=d[i];hold.walker=Walker;}
            U.Button(DesignRoot,"Interact","交互 E",1740,940,160,65,()=>{if(chapter==2&&kitchenScene!=null){kitchenScene.InteractNearby();return;}Hotspot? near=null;float distance=260;foreach(var h in hotspots){float dist=Vector2.Distance(Walker.Position,h.point);if(dist<distance){near=h;distance=dist;}}if(near.HasValue)near.Value.action();else Toast("靠近一个物件，或点击调查点走过去。");},true);
        }
        private void RefreshRail(){if(State==null||objective==null)return;objective.text=Objective().Split('\n')[0];progressText.text="恢复 "+ReforgeRules.Progress(State)+"%"+(State.egg?" · 彩蛋已收录":"");}
        public void Open(string name,int index=0){if(roadJourney!=null&&roadJourney.Ended)return;if(chapter==3&&roadJourney!=null&&(name=="roadclue"||name=="roadmap"||name=="journal"||name=="evidence"||name=="map"||name=="dialogue")){Close();roadJourney.OpenFieldGuide();return;}screen=name;detail=index;selected=-1;checkedJigsaw=false;trace.Clear();RenderOverlay();if(Walker!=null)Walker.blocked=true;}
        public void Close(){CancelGalleryError();if(roadJourney!=null)roadJourney.CloseFieldGuide();if(overlay!=null)overlay.gameObject.SetActive(false);overlay=null;content=null;screen="";trace.Clear();if(Walker!=null)Walker.blocked=(roadJourney!=null&&roadJourney.BlocksGameplay)||ReforgeTestBench.IsOpen;}
        private void RenderOverlay()
        {
            CancelGalleryError();
            if(overlay!=null)overlay.gameObject.SetActive(false);
            bool chapterUI = !U.Baking && !home && !menu;
            bool shared=ReforgeSharedUI.Contains(screen);
            if (chapterUI && screen == "hint" && DesignRoot.Find("界面_map_0") != null)
            {
                shared = false;
            }
            string key = "界面_" + screen + "_" + (shared ? 0 : detail);
            if (chapterUI && screen == "hint" && !shared) key = "界面_map_0";
            bool playSecret = chapterUI && screen == "secret" && !State.egg;
            if (playSecret) key = "界面_secret_puzzle";
            Transform existing = DesignRoot.Find(key);
            if (existing == null && playSecret)
            {
                existing = Instantiate(SharedLibrary.secretPuzzles[chapter-1], DesignRoot, false).transform;
                existing.name = key;
            }
            if (existing == null && shared && !U.Baking) existing = SharedOverlay(screen);
            if(existing==null){if(!U.Baking)throw new InvalidOperationException("缺少可编辑界面预制体："+key);existing=new GameObject(key,typeof(RectTransform)).transform;existing.SetParent(DesignRoot,false);var r=(RectTransform)existing;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=Vector2.zero;r.sizeDelta=new Vector2(1920,1080);}
            if(shared&&existing.GetComponent<ReforgeSharedView>()==null)existing.gameObject.AddComponent<ReforgeSharedView>();overlay=(RectTransform)existing;overlay.gameObject.SetActive(true);overlay.SetAsLastSibling();
            if (chapterUI && screen == "settings" && overlay.Find("Panel") != null)
            {
                BindChapterSettings();
                content = overlay;
                return;
            }
            if (chapter == 4 && screen == "stars" && BindGalleryLetterGrid(detail)) return;
            U.Clear(overlay);
            var shade=U.Panel(overlay,"全屏底图",0,0,1920,1080,U.Paper);shade.raycastTarget=true;
            U.Text(overlay,"近景标题",ScreenTitle(),65,30,1400,65,40,U.Ink,true);
            U.Button(overlay,"CloseOverlay",chapter==3&&screen=="secret"?"返回沙地路口":"返回 Esc",1600,25,250,65,Close,false,26);
            content=(screen=="water"||screen=="smoke"||screen=="seats")?U.Rect(overlay,"内容",60,135,1800,930):U.Rect(overlay,"内容",85,165,1730,800);U.Clear(content);
            // The new four-corridor letter puzzles are authored by code first.
            // Let their missing view nodes be created at runtime; the same
            // nodes are still baked by ReforgeAuthoring when the prefab build
            // command is run.
            bool dynamicStarView = (screen == "stars" || (playSecret && chapter == 1 && content.Find("SecretFarmWater") == null)) && !U.Baking;
            if (dynamicStarView) U.Baking = true;
            try
            {
                switch(screen){
                    case "pause":RenderPause();break;case "newgame":RenderNewGame();break;case "name":RenderName();break;case "settings":RenderSettings();break;case "collection":RenderCollection();break;case "map":RenderMap();break;
                    case "art":RenderArtwork();break;case "journal":RenderJournal();break;case "hint":RenderHint();break;case "secret":RenderSecret();break;case "restore":RenderRestore();break;
                    default:RenderPuzzle();break;
                }
            }
            finally { if (dynamicStarView) U.Baking = false; }
        }
        private string ScreenTitle()
        {
            switch(screen){case "pause":return "暂歇片刻";case "newgame":return "开始一段新旅程";case "name":return "落款入画";case "settings":return "声音与操作";case "collection":return "画像砖录";case "art":return UIContent.artworks[detail].title;case "journal":return "旅程手记";case "hint":return "循着线索想一想";case "secret":return "画外余韵";case "restore":return "砖画重现";default:return PuzzleTitle();}
        }
        private void RenderPause()
        {
            U.Text(content,"暂歇说明","进度会在每次机关操作后自动保存。\n你仍可重访已经恢复的场景，寻找画外的线索。",70,40,1500,160,32);
            U.Button(content,"Resume","继续调查",70,260,450,80,Close,true);U.Button(content,"BackSelect","返回选关",570,260,450,80,()=>LoadScene("Select"));U.Button(content,"BackHome","返回主页",1070,260,450,80,()=>LoadScene("Index"));
            U.Button(content,"PauseSettings","声音设置",70,400,450,75,()=>Open("settings"));
        }
        private void RenderNewGame()
        {
            U.Text(content,"重开确认","新旅程会清除当前的关卡与收藏进度。\n确认后留下你的名字，重新走进五幅砖画。",80,80,1550,180,34);
            U.Button(content,"CancelNew","保留当前旅程",250,360,500,85,Close,true);
            U.Button(content,"ConfirmNew","确认开始新旅程",900,360,500,85,()=>{if(DataSystem.instance!=null&&DataSystem.instance.StartNewGame()){afterNaming="Select";SaveManager.Instance.SetString("Game.ResumeScene","Select");SaveManager.Instance.Save();Open("name");}else Toast("存档重置未完成，请保留当前进度并检查存档权限。");});
        }
        private void RenderName()
        {
            U.Text(content,"取名说明","在画卷上留下旅人的名字。\n可用汉字、字母或数字，最多十二个字。",220,55,1300,140,34,U.Ink,true);
            var paper=U.Panel(content,"NameInput",220,235,1250,100,U.Light);paper.raycastTarget=true;U.Outline(content,220,235,1250,100,U.LineColor,3);
            var input=U.Component<InputField>(paper.gameObject);input.targetGraphic=paper;input.characterLimit=12;
            input.textComponent=U.Text(paper.transform,"NameText","",25,8,1200,84,38,U.Ink,false,TextAnchor.MiddleLeft);
            input.placeholder=U.Text(paper.transform,"NamePlaceholder","旅人姓名",25,8,1200,84,38,U.Muted,false,TextAnchor.MiddleLeft);
            input.text=DataSystem.instance!=null&&DataSystem.instance.HasSavedPlayerName()?DataSystem.instance.GetPlayerName():"";
            U.Button(content,"NameConfirm","落款 · 进入画卷",480,410,750,90,()=>{
                string name=input.text.Trim();if(string.IsNullOrEmpty(name)){Toast("请留下一个名字。");return;}
                foreach(char c in name)if(!char.IsLetterOrDigit(c)){Toast("名字请使用汉字、字母或数字。");return;}
                if(DataSystem.instance==null){Toast("姓名暂未保存，请稍后再试。");return;}
                DataSystem.instance.SavePlayerName(name);SaveManager.Instance.SetString("Game.ResumeScene",afterNaming);if(!SaveManager.Instance.SaveNow()){Toast("姓名未能写入存档，请检查存储空间。");return;}LoadScene(afterNaming);
            },true,32);
        }
        private void RenderSettings()
        {
            U.Text(content,"操作说明","电脑  WASD / 方向键移动，E交互，Esc返回。\n触屏  点击物件前往调查，左下方向键移动。\n机关支持点击操作，拓片支持拖拽；大图支持滚轮和双指缩放。",60,30,1600,190,29);
            SliderControl("音乐",280,DataSystem.instance!=null?DataSystem.instance.GetSettingsMusicVolume():.72f,v=>{if(DataSystem.instance!=null)DataSystem.instance.SaveSettingsMusicVolume(v);});
            SliderControl("音效",440,DataSystem.instance!=null?DataSystem.instance.GetSettingsSoundVolume():.82f,v=>{if(DataSystem.instance!=null)DataSystem.instance.SaveSettingsSoundVolume(v);});
        }
        private void SliderControl(string title,float y,float value,Action<float> set)
        {
            U.Text(content,title+"标题",title,80,y,300,70,35);
            Image bg=U.Panel(content,title+"滑条",420,y+10,1000,45,U.LineColor);var slider=U.Component<Slider>(bg.gameObject);slider.minValue=0;slider.maxValue=1;
            Image fill=U.Panel(bg.transform,"Fill",0,0,1000,45,U.Rust);slider.fillRect=fill.rectTransform;
            Image handle=U.Panel(bg.transform,"Handle",0,-10,38,65,U.Ink);slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.onValueChanged.RemoveAllListeners();slider.value=value;slider.onValueChanged.AddListener(v=>set(v));
        }
        private void RenderCollection()
        {
            for(int i=0;i<10;i++){
                int index=i;int chapterIndex=i%5;float x=(i%5)*345,y=(i/5)*325;string id=i<5?ReforgeRules.BrickIds[chapterIndex]:ReforgeRules.EggIds[chapterIndex];bool unlocked=!U.CollectionPreviewLocked&&(TestMode||(DataSystem.instance!=null&&DataSystem.instance.IsBrickUnlocked(id)));
                U.Panel(content,"收藏卡"+i,x,y,325,305,new Color(.92f,.81f,.61f));
                if(unlocked)U.Art(content,"收藏图"+i,UIContent.artworks[i].picture,x+10,y+5,305,210);
                else U.Text(content,"未收录"+i,"尚待寻访",x+20,y+70,285,90,35,U.Muted,true,TextAnchor.MiddleCenter);
                U.Button(content,"Collection"+i,unlocked?UIContent.artworks[i].title:"未收录",x+10,y+227,305,60,()=>{if(unlocked)Open("art",index);});
            }
        }
        private void RenderArtwork()
        {
            var artwork=UIContent.artworks[detail];Sprite sprite=artwork.picture;
            var viewport=U.Rect(content,"大图视口",0,0,1190,650);U.Component<RectMask2D>(viewport.gameObject);
            Image image=U.Art(viewport,"可缩放砖画",sprite,0,0,1190,650);image.raycastTarget=true;var zoom=U.Component<ReforgeZoom>(image.gameObject);if(!U.Baking)zoom.Set(1);
            U.Text(content,"图片说明",artwork.description,1240,30,450,350,27,U.Muted);
            U.Button(content,"ZoomIn","放大",1240,425,210,65,()=>zoom.Set(2));U.Button(content,"ZoomFit","适合画面",1470,425,210,65,()=>zoom.Set(1));
            U.Text(content,"缩放说明","滚轮 / 双指缩放\n放大后可拖动查看",1240,530,450,100,25);
        }
        private bool checkedJigsaw;

        private void RenderChapterJigsaw()
        {
            bool ready = ReforgeRules.MainReady(State);
            var picture = art.mainBricks[chapter-1];
            for (int i = 0; i < 9; i++)
            {
                int slot = i;
                int piece = State.values[50+i];
                float x = 100 + i % 3 * 300;
                float y = 85 + i / 3 * 210;
                var rect = U.Rect(content, "JigsawPiece" + i, x, y, 294, 204);
                var image = rect.GetComponent<RawImage>();
                image.texture = picture.texture;
                image.uvRect = new Rect(piece % 3 / 3f, (2 - piece / 3) / 3f, 1f/3, 1f/3);
                image.color = !ready && piece == 8 ? new Color(.25f,.18f,.1f,.2f) : Color.white;
                var button = rect.GetComponent<Button>();
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() =>
                {
                    if (!ready || State.complete) return;
                    checkedJigsaw = false;
                    if (selected < 0)
                    {
                        selected = slot;
                        RenderOverlay();
                        return;
                    }
                    int first = selected;
                    selected = -1;
                    Act("jigsaw.swap", first * 9 + slot);
                });
                U.Outline(content, x, y, 294, 204, U.LineColor, 2);
            }
            foreach (var line in content.GetComponentsInChildren<ReforgeInkPath>(true))
            {
                if (line.transform.parent != content) continue;
                var binding = line.GetComponent<ReforgeViewNode>().binding;
                int index;
                if (!int.TryParse(binding.Substring(binding.LastIndexOf('#') + 1), out index)) continue;
                line.color = index / 4 == selected ? U.Rust : U.LineColor;
                line.width = index / 4 == selected ? 7 : 2;
                line.SetVerticesDirty();
            }
            var description = content.Find("结语").GetComponent<Text>();
            description.gameObject.SetActive(true);
            description.text = State.done[20] ? Ending().Replace("\n\n", "\n") : ready
                ? "依次点选两块残片交换位置。\n\n拼好后点击「确定」收录砖画。"
                : chapter == 5 ? "车马抵达宅院后，才能拼合九块残片。"
                : "完成本关任务后，才能拼合九块残片。";
            content.Find("提示正确").gameObject.SetActive(State.done[20]);
            content.Find("提示正确").GetComponent<Text>().text = State.complete ? "主砖已收录" : "拼图完成，点击确定收录主砖";
            content.Find("提示错误").gameObject.SetActive(checkedJigsaw && !State.done[20]);
            var confirm = content.Find("WaterTest").GetComponent<Button>();
            confirm.gameObject.SetActive(true);
            confirm.interactable = ready;
            confirm.transform.Find("Label").gameObject.SetActive(true);
            confirm.transform.Find("Label").GetComponent<Text>().text = State.complete ? "回到选关" : "确定";
            var secret = content.Find("ChapterSecret");
            if (secret == null)
            {
                secret = Instantiate(confirm.transform, content, false);
                secret.name = "ChapterSecret";
                secret.GetComponent<ReforgeViewNode>().binding = "ChapterSecret#0";
                ((RectTransform)secret).anchoredPosition += Vector2.down * 80;
                var button = secret.GetComponent<Button>();
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => Open("secret"));
            }
            secret.gameObject.SetActive(true);
            secret.GetComponent<Button>().interactable = true;
            var caption = secret.Find("Label").GetComponent<Text>();
            caption.gameObject.SetActive(true);
            caption.text = State.egg ? "查看藏画" : "寻找彩蛋";
            confirm.onClick.RemoveAllListeners();
            confirm.onClick.AddListener(() =>
            {
                if (State.complete) LoadScene("Select");
                else if (State.done[20]) FinishChapter();
                else
                {
                    checkedJigsaw = true;
                    RenderOverlay();
                }
            });
        }

        private void RenderRestore()
        {
            if (content.Find("WaterTest") != null)
            {
                RenderChapterJigsaw();
                return;
            }
            bool ready=ReforgeRules.MainReady(State);int[] fallback={1,2,0,3,5,4,7,8,6};
            U.Text(content,"拼图说明",ready?"最后残片已取得。选择两块残片交换，复原完整砖画。":"先完成本关任务，取得缺失残片。其余砖画可以先观察。",40,0,1550,60,27);
            for(int i=0;i<9;i++){
                int slot=i,id=State.values[50+i]>=0?State.values[50+i]:fallback[i];float x=100+(i%3)*300,y=85+(i/3)*210;
                var rect=U.Rect(content,"JigsawPiece"+i,x,y,294,204);var image=U.Component<RawImage>(rect.gameObject);image.texture=art.mainBricks[chapter-1].texture;image.uvRect=new Rect((id%3)/3f,(2-id/3)/3f,1f/3,1f/3);image.color=!ready&&id==8?new Color(.25f,.18f,.1f,.2f):Color.white;
                var button=U.Component<Button>(rect.gameObject);button.targetGraphic=image;button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>{if(!ready){Toast("缺失残片还未取得，请先完成本关任务。");return;}if(selected<0){selected=slot;RenderOverlay();}else{int first=selected;selected=-1;Act("jigsaw.swap",first*9+slot);}});
                U.Outline(content,x,y,294,204,selected==i?U.Rust:U.LineColor,selected==i?7:2);
            }
            U.Text(content,"结语",State.done[20]?Ending():"对照相邻的墨线、人物和器物，接上九块残片。\n\n拼图进度会保存，离开后可以继续。",1170,60,520,310,31,U.Ink,true);
            U.Button(content,"JigsawReference","查看完整参考图",1160,400,530,65,()=>Open("art",chapter-1));
            var finish=U.Button(content,"FinishChapter",State.complete?"回到选关":"收录主砖 · 完成本关",1160,500,530,85,()=>{if(State.complete){LoadScene("Select");return;}FinishChapter();},true,27);finish.interactable=State.complete||State.done[20];
            if(State.complete)U.Button(content,"KeepExploring","继续寻找彩蛋",1160,625,530,70,Close);
        }
        private void FinishChapter()
        {
            if(finishing||!ReforgeRules.MainReady(State)||!State.done[20])return;finishing=true;Act("finish",0,null,false);
            if(!TestMode&&DataSystem.instance!=null){DataSystem.instance.UnlockBrick(ReforgeRules.BrickIds[chapter-1]);if(chapter<5)DataSystem.instance.UnlockLevel(chapter+1);else SaveManager.Instance.SetInt("Reforge.CampaignCompleted",1);SaveManager.Instance.SetString("Game.ResumeScene","Select");SaveManager.Instance.Save();}
            finishing=false;
            RenderOverlay();
        }
    }
}
