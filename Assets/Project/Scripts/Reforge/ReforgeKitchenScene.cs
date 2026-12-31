using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace DustBricks.Reforge
{
    public sealed class ReforgeKitchenScene : MonoBehaviour
    {
        [Serializable] public sealed class Investigation
        {
            public string title, overlay;
            public Transform approach;
            public BoxCollider2D hitArea;
            public Collider2D proximityCollider;
            public float interactionRadius=2.15f;
            public TextMesh label;
            [NonSerialized] public UnityEngine.UI.Button marker;
        }
        public Transform worldRoot;
        public Camera sceneCamera;
        public RuntimeAnimatorController leftChefAnimation, rightChefAnimation;
        public RuntimeAnimatorController banquetAnimation;
        public Animator[] chefAnimators = new Animator[0];
        public ReforgeWalker walker;
        public ReforgeKitchenMotor motor;
        public List<Investigation> investigations = new List<Investigation>();
        [NonSerialized] public ReforgeGame game;
        public const int ObstacleLayer=30, PlayerLayer=29, InvestigationLayer=28;
        private readonly List<RaycastResult> uiHits=new List<RaycastResult>();
        private readonly Collider2D[] overlaps=new Collider2D[8];
        private readonly RaycastHit2D[] casts=new RaycastHit2D[8];
        private ContactFilter2D solidFilter;
        private PhysicsScene2D physicsScene;
        private PhysicsMaterial2D feetMaterial;
        private bool oldLayerIgnore;
        private bool bound;

        private GameObject Node(Transform parent,string title,int layer=ObstacleLayer)
        { var go=new GameObject(title);go.layer=layer;go.transform.SetParent(parent,false);return go; }
        private SpriteRenderer Art(string title,Sprite sprite,Rect mapRect,int order)
        {
            var target=Node(worldRoot,title).AddComponent<SpriteRenderer>();target.sprite=sprite;
            if(sprite==null)return target;
            Vector2 size=mapRect.size/100;
            // The background fills the scene; separate props preserve their source aspect ratio.
            Vector2 scale=new Vector2(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y);
            if(title!="场景背景")scale=Vector2.one*Mathf.Min(scale.x,scale.y);
            target.transform.localScale=new Vector3(scale.x,scale.y,1);
            Vector2 center=new Vector2(mapRect.center.x,-mapRect.center.y)/100;
            target.transform.localPosition=(Vector3)center-Vector3.Scale(sprite.bounds.center,target.transform.localScale);
            target.sortingOrder=order;return target;
        }
        private void Obstacle(string title,float x,float y,float width,float height)
        {
            var collider=Node(worldRoot,title).AddComponent<BoxCollider2D>();
            collider.transform.localPosition=new Vector3((x+width*.5f)/100,-(y+height*.5f)/100,0);
            collider.size=new Vector2(width,height)/100;collider.isTrigger=false;
        }
        private void InvestigationPoint(string title,string overlay,Vector2 target,Vector2 approach,Font font)
        {
            var spot=new Investigation { title=title,overlay=overlay };
            var root=Node(worldRoot,title,InvestigationLayer);
            root.transform.localPosition=new Vector3(target.x,-target.y)/100;
            spot.hitArea=root.AddComponent<BoxCollider2D>();spot.hitArea.size=new Vector2(1.9f,.7f);spot.hitArea.isTrigger=true;
            spot.approach=Node(worldRoot,title+"_站立点",InvestigationLayer).transform;
            spot.approach.localPosition=new Vector3(approach.x,-approach.y)/100;
            spot.label=Node(root.transform,"名称",InvestigationLayer).AddComponent<TextMesh>();
            // Put the captions on clear floor space beside the objects.
            var labelPoint = approach;
            if (overlay == "dialogue") labelPoint.x -= 125;
            if (overlay == "rubbing") labelPoint.x -= 65;
            spot.label.transform.localPosition = new Vector3(labelPoint.x - target.x, target.y - labelPoint.y) / 100;
            spot.label.text=title;spot.label.font=font;spot.label.fontSize=24;spot.label.characterSize=.1f;
            spot.label.anchor=TextAnchor.MiddleCenter;spot.label.color=ReforgeUI.Ink;
            var renderer=spot.label.GetComponent<MeshRenderer>();renderer.sortingOrder=2000;
            if(font!=null)renderer.sharedMaterial=font.material;
            investigations.Add(spot);
        }
        // Called by the editor authoring tool and as a fallback for previously installed prefabs.
        public void BuildLayout(ReforgeArtCatalog art)
        {
            if(worldRoot!=null)return;
            worldRoot=Node(transform,"第二关_原生2D场景").transform;
            Art("场景背景",art.backgrounds[1],new Rect(0,0,1920,1080),-1000);
            Art("庖厨甲",art.chefParts[0],new Rect(640,432,250,180),160);
            Art("庖厨乙",art.chefParts[1],new Rect(904,432,250,180),160);
            Art("庖厨案板",art.chefParts[2],new Rect(640,610,520,145),175);
            Obstacle("左墙_Collider2D",0,245,45,835);
            Obstacle("右墙_Collider2D",1875,245,45,835);
            Obstacle("后墙_Collider2D",0,0,1920,265);
            Obstacle("下边界_Collider2D",0,1050,1920,30);
            Obstacle("灶台_Collider2D",65,270,515,190);
            Obstacle("储物架_Collider2D",815,240,315,45);
            Obstacle("左宴桌_Collider2D",605,348,260,106);
            Obstacle("中宴桌_Collider2D",935,348,268,106);
            Obstacle("右宴桌_Collider2D",1260,348,280,106);
            Obstacle("舞台_Collider2D",1440,155,435,190);
            Obstacle("庖厨案板_Collider2D",645,640,510,105);
            Obstacle("左庖厨_Collider2D",720,574,100,35);
            Obstacle("右庖厨_Collider2D",985,574,100,35);
            Obstacle("陶罐与竹筐_Collider2D",30,420,160,115);
            InvestigationPoint("灶台烟道","smoke",new Vector2(330,400),new Vector2(350,515),art.bodyFont);
            InvestigationPoint("检查酒壶","vase",new Vector2(960,245),new Vector2(960,318),art.bodyFont);
            InvestigationPoint("拓印旧签","rubbing",new Vector2(535,730),new Vector2(535,790),art.bodyFont);
            InvestigationPoint("宴厅座次","seats",new Vector2(1430,440),new Vector2(1430,515),art.bodyFont);
            InvestigationPoint("器物残画","vessels",new Vector2(1580,650),new Vector2(1580,720),art.bodyFont);
            InvestigationPoint("与庖长交谈","dialogue",new Vector2(925,720),new Vector2(925,805),art.bodyFont);
            InvestigationPoint("舞台与鼓纹","drums",new Vector2(1730,300),new Vector2(1730,410),art.bodyFont);
            var actor=Node(worldRoot,"主角",PlayerLayer);
            actor.transform.localPosition=new Vector3(9.6f,-8.7f,0);
            var body=actor.AddComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;
            body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var feet=actor.AddComponent<BoxCollider2D>();feet.size=new Vector2(.32f,.18f);
            motor=actor.AddComponent<ReforgeKitchenMotor>();motor.body=body;motor.feet=feet;
            motor.visual=Node(actor.transform,"角色外观",PlayerLayer).AddComponent<SpriteRenderer>();
            motor.visual.sprite=art.idle[0];motor.art=art;motor.scene=this;
            walker=actor.AddComponent<ReforgeWalker>();walker.kitchenMotor=motor;walker.art=art;motor.walker=walker;
            sceneCamera=Node(worldRoot,"第二关_正交相机").AddComponent<Camera>();
            sceneCamera.transform.localPosition=new Vector3(9.6f,-5.4f,-10);
            sceneCamera.orthographic=true;sceneCamera.orthographicSize=5.4f;
            sceneCamera.clearFlags=CameraClearFlags.SolidColor;sceneCamera.backgroundColor=ReforgeUI.Paper;
            sceneCamera.depth=10;sceneCamera.cullingMask=(1<<ObstacleLayer)|(1<<PlayerLayer)|(1<<InvestigationLayer);
        }
        private bool ConfigureCompositeChefAnimation()
        {
            if(banquetAnimation==null)banquetAnimation=Resources.Load<RuntimeAnimatorController>("Reforge/ChefAnimations/PaochuChoppingV3");
            Sprite first=Resources.Load<Sprite>("Reforge/ChefAnimations/V3/chop_01");
            if(banquetAnimation==null||first==null)return false;
            Transform group=worldRoot.Find("庖厨切菜_完整8帧");
            if(group==null)
            {
                group=Node(worldRoot,"庖厨切菜_完整8帧").transform;
                var board=worldRoot.Find("庖厨案板").GetComponent<SpriteRenderer>();
                float width=board.sprite.bounds.size.x*Mathf.Abs(board.transform.localScale.x);
                Vector3 center=board.transform.localPosition+Vector3.Scale(board.sprite.bounds.center,board.transform.localScale);
                float top=center.y+board.sprite.bounds.extents.y*Mathf.Abs(board.transform.localScale.y);
                // Source board spans about 1420 pixels. Align its centre/top with the authored board.
                float scale=width/(1420f/first.pixelsPerUnit);
                group.localScale=Vector3.one*scale;
                Vector3 anchor=new Vector3((768-first.pivot.x)/first.pixelsPerUnit,(first.rect.height-530-first.pivot.y)/first.pixelsPerUnit,0);
                group.localPosition=new Vector3(center.x,top,0)-anchor*scale;
                var picture=group.gameObject.AddComponent<SpriteRenderer>();picture.sortingOrder=board.sortingOrder;
            }
            group.gameObject.SetActive(true);
            group.GetComponent<SpriteRenderer>().sprite=first;
            var animator=group.GetComponent<Animator>();if(animator==null)animator=group.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController=banquetAnimation;animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.updateMode=AnimatorUpdateMode.Normal;
            chefAnimators=new[]{animator};
            foreach(string title in new[]{"庖厨甲","庖厨乙","庖厨案板"})
            {
                Transform legacy=worldRoot.Find(title);if(legacy!=null)legacy.gameObject.SetActive(false);
            }
            return true;
        }
        public void ConfigureChefAnimations()
        {
            if(worldRoot==null)return;
            if(ConfigureCompositeChefAnimation())return;
            if(leftChefAnimation==null)leftChefAnimation=Resources.Load<RuntimeAnimatorController>("Reforge/ChefAnimations/LeftChef");
            if(rightChefAnimation==null)rightChefAnimation=Resources.Load<RuntimeAnimatorController>("Reforge/ChefAnimations/RightChef");
            var boundAnimators=new List<Animator>();
            string[] names={"庖厨甲","庖厨乙"};string[] sprites={"left_01","right_01"};
            RuntimeAnimatorController[] controllers={leftChefAnimation,rightChefAnimation};
            for(int i=0;i<names.Length;i++)
            {
                Transform actor=worldRoot.Find(names[i]);
                Sprite first=Resources.Load<Sprite>("Reforge/ChefAnimations/"+sprites[i]);
                if(actor==null||first==null||controllers[i]==null)continue;
                var renderer=actor.GetComponent<SpriteRenderer>();
                Vector3 center=actor.localPosition;
                if(renderer.sprite!=null)center+=Vector3.Scale(renderer.sprite.bounds.center,actor.localScale);
                float scale=Mathf.Min(2.5f/first.bounds.size.x,1.8f/first.bounds.size.y);
                actor.localScale=Vector3.one*scale;
                actor.localPosition=center-Vector3.Scale(first.bounds.center,actor.localScale);
                renderer.sprite=first;
                var animator=actor.GetComponent<Animator>();if(animator==null)animator=actor.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController=controllers[i];animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.updateMode=AnimatorUpdateMode.Normal;
                boundAnimators.Add(animator);
            }
            chefAnimators=boundAnimators.ToArray();
        }
        public void ConfigureObjectInteractions()
        {
            if(worldRoot==null)return;
            var stove=worldRoot.Find("灶台_Collider2D");
            foreach(var spot in investigations)
            {
                if(spot.interactionRadius<=0)spot.interactionRadius=2.15f;
                if(spot.overlay!="smoke"||stove==null)continue;
                var solid=stove.GetComponent<BoxCollider2D>();if(solid==null)continue;
                spot.proximityCollider=solid;spot.interactionRadius=1.2f;
                Vector3 a=worldRoot.InverseTransformPoint(solid.transform.TransformPoint(solid.offset-solid.size*.5f));
                Vector3 b=worldRoot.InverseTransformPoint(solid.transform.TransformPoint(solid.offset+solid.size*.5f));
                Vector3 lower=new Vector3(Mathf.Min(a.x,b.x)-.15f,Mathf.Min(a.y,b.y)-.1f,0);
                Vector3 upper=new Vector3(Mathf.Max(a.x,b.x)+.15f,Mathf.Min(-.1f,Mathf.Max(a.y,b.y)+2.7f),0);
                Vector3 localA=spot.hitArea.transform.InverseTransformPoint(worldRoot.TransformPoint(lower));
                Vector3 localB=spot.hitArea.transform.InverseTransformPoint(worldRoot.TransformPoint(upper));
                spot.hitArea.offset=(localA+localB)*.5f;
                spot.hitArea.size=new Vector2(Mathf.Abs(localB.x-localA.x),Mathf.Abs(localB.y-localA.y));
            }
        }
        private float InvestigationDistance(Investigation spot)
        {
            Vector2 position=motor.body.position;
            return spot.proximityCollider!=null?Vector2.Distance(position,spot.proximityCollider.ClosestPoint(position)):
                Vector2.Distance(position,spot.approach.position);
        }
        private void ApproachOrOpen(Investigation spot)
        {
            if(motor==null||motor.Paused)return;
            if(InvestigationDistance(spot)<=spot.interactionRadius){game.Open(spot.overlay);return;}
            motor.Go(worldRoot.InverseTransformPoint(spot.approach.position)*100,()=>{
                if(!motor.Paused&&InvestigationDistance(spot)<=spot.interactionRadius)game.Open(spot.overlay);
            });
        }
        public void InteractAt(Vector2 worldPoint)
        {
            if(motor==null||motor.Paused)return;
            foreach(var spot in investigations)if(spot.hitArea!=null&&spot.hitArea.OverlapPoint(worldPoint)){ApproachOrOpen(spot);return;}
            motor.Go(worldRoot.InverseTransformPoint(worldPoint)*100,null);
        }
        public void Bind(ReforgeGame owner)
        {
            game=owner;BuildLayout(owner.art);
            foreach (var spot in investigations)
            {
                if (spot.label == null || owner.DesignRoot == null) continue;
                spot.label.gameObject.SetActive(false);
                if (spot.marker == null)
                    spot.marker = owner.CreateInvestigationLabel(owner.DesignRoot, spot.title, () => ApproachOrOpen(spot));
            }
            worldRoot.gameObject.SetActive(true);ConfigureChefAnimations();ConfigureObjectInteractions();
            physicsScene=worldRoot.gameObject.scene.GetPhysicsScene2D();
            feetMaterial=new PhysicsMaterial2D("第二关_无摩擦脚底"){friction=0,bounciness=0};motor.feet.sharedMaterial=feetMaterial;
            solidFilter=new ContactFilter2D();solidFilter.SetLayerMask(1<<ObstacleLayer);solidFilter.useTriggers=false;
            oldLayerIgnore=Physics2D.GetIgnoreLayerCollision(PlayerLayer,ObstacleLayer);
            Physics2D.IgnoreLayerCollision(PlayerLayer,ObstacleLayer,false);bound=true;
            motor.scene=this;motor.walker=walker;walker.kitchenMotor=motor;
            Physics2D.SyncTransforms();motor.Teleport(owner.playerStart);RefreshState();RefreshNearbyLabels();
        }
        public void RefreshState()
        {
            if(game==null||game.State==null)return;
            foreach(var spot in investigations)
                if(spot.overlay=="smoke")spot.label.text=game.State.done[0]?"灶台 · 炉火已燃":"灶台烟道";
        }
        public void InteractNearby()
        {
            if(motor==null||motor.Paused)return;
            Investigation closest=null;float nearest=float.MaxValue;
            foreach(var spot in investigations)
            {
                float distance=InvestigationDistance(spot);
                if(distance<=spot.interactionRadius&&distance<nearest){nearest=distance;closest=spot;}
            }
            if(closest!=null)game.Open(closest.overlay);
            else game.Toast("靠近灶台、桌案或庖长后按 E 交互。");
        }
        public void RefreshNearbyLabels()
        {
            bool visible = !game.HasOpenOverlay && !ReforgeTestBench.IsOpen;
            foreach (var spot in investigations)
            {
                if (spot.marker == null)
                {
                    if (spot.label != null) spot.label.gameObject.SetActive(visible);
                    continue;
                }
                spot.marker.gameObject.SetActive(visible);
                if (!visible) continue;
                var viewport = sceneCamera.WorldToViewportPoint(spot.label.transform.position);
                var local = Rect.NormalizedToPoint(game.DesignRoot.rect, viewport);
                var rect = (RectTransform)spot.marker.transform;
                rect.localPosition = local - rect.rect.center;
                spot.marker.GetComponentInChildren<UnityEngine.UI.Text>().text = spot.label.text;
            }
        }
        private void LateUpdate()
        {
            if(game==null||motor==null)return;
            foreach(var animator in chefAnimators)if(animator!=null)animator.speed=game.HasOpenOverlay||ReforgeTestBench.IsOpen?0:1;
            sceneCamera.orthographicSize=Mathf.Max(5.4f,9.6f/Mathf.Max(.1f,sceneCamera.aspect));
            RefreshNearbyLabels();
            if(motor.Paused)return;
            bool touch=Input.touchCount>0;
            if(touch?Input.GetTouch(0).phase!=TouchPhase.Began:!Input.GetMouseButtonDown(0))return;
            Vector2 screenPoint=touch?Input.GetTouch(0).position:(Vector2)Input.mousePosition;
            if(EventSystem.current!=null)
            {
                uiHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=screenPoint},uiHits);
                if(uiHits.Count>0)return;
            }
            Vector3 point=sceneCamera.ScreenToWorldPoint(new Vector3(screenPoint.x,screenPoint.y,10));
            InteractAt(point);
        }
        public bool CanStand(Vector2 local)
        {
            if(local.x<.65f||local.x>18.5f||local.y> -2.9f||local.y< -10.25f)return false;
            return physicsScene.OverlapBox(worldRoot.TransformPoint(local),new Vector2(.36f,.22f),0,solidFilter,overlaps)==0;
        }
        public Vector2 FindFree(Vector2 local)
        {
            if(CanStand(local))return local;
            for(float r=.2f;r<22;r+=.2f)for(int i=0;i<32;i++)
            {float a=i*Mathf.PI/16;Vector2 p=local+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;if(CanStand(p))return p;}
            return new Vector2(9.6f,-8.7f);
        }
        private bool Clear(Vector2 a,Vector2 b)
        {
            Vector2 from=worldRoot.TransformPoint(a),to=worldRoot.TransformPoint(b),delta=to-from;
            return physicsScene.BoxCast(from,new Vector2(.36f,.22f),0,delta.normalized,delta.magnitude,solidFilter,casts)==0;
        }
        public List<Vector2> FindRoute(Vector2 start,Vector2 target)
        {
            target=FindFree(target);
            if(CanStand(target)&&Clear(start,target))return new List<Vector2>{target};
            const float step=.25f;const int width=78,height=45;
            Func<Vector2,int> index=p=>Mathf.Clamp(Mathf.RoundToInt(-p.y/step),0,height-1)*width+Mathf.Clamp(Mathf.RoundToInt(p.x/step),0,width-1);
            Func<int,Vector2> point=n=>new Vector2(n%width*step,-(n/width)*step);
            int first=index(start);var open=new List<int>{first};var visited=new HashSet<int>();
            var previous=new Dictionary<int,int>();var scores=new Dictionary<int,float>{{first,0}};
            while(open.Count>0&&visited.Count<width*height)
            {
                int best=0;float cost=float.MaxValue;
                for(int i=0;i<open.Count;i++){float f=scores[open[i]]+Vector2.Distance(point(open[i]),target);if(f<cost){cost=f;best=i;}}
                int current=open[best];open.RemoveAt(best);Vector2 here=current==first?start:point(current);
                if(Vector2.Distance(here,target)<step*1.5f&&Clear(here,target))
                {
                    var route=new List<Vector2>{target};while(current!=first){route.Add(point(current));current=previous[current];}route.Reverse();return route;
                }
                visited.Add(current);
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                {
                    if(dx==0&&dy==0)continue;int x=current%width+dx,y=current/width+dy;
                    if(x<0||x>=width||y<0||y>=height)continue;int next=y*width+x;Vector2 p=point(next);
                    if(visited.Contains(next)||!CanStand(p)||!Clear(here,p))continue;
                    float score=scores[current]+Vector2.Distance(here,p);
                    if(!scores.TryGetValue(next,out float old)||score<old){scores[next]=score;previous[next]=current;if(!open.Contains(next))open.Add(next);}
                }
            }
            return new List<Vector2>();
        }
        private void OnDestroy(){if(bound)Physics2D.IgnoreLayerCollision(PlayerLayer,ObstacleLayer,oldLayerIgnore);if(feetMaterial!=null){if(Application.isPlaying)Destroy(feetMaterial);else DestroyImmediate(feetMaterial);}}
    }
}
