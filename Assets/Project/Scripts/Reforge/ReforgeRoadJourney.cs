using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    public sealed class ReforgeRoadJourney : MonoBehaviour
    {
        public ReforgeGame game; public ReforgeWalker walker; public ReforgeNavigation navigation;
        public ReforgeRoadStage[] stages = new ReforgeRoadStage[7];
        public float transitionSpeed = 420;
        public bool travelling;
        public bool autoCrossing=true;
        public CanvasGroup transitionCurtain;
        public float transitionSeconds = .3f;
        [Range(0,1)] public float ambushProbability=.5f;
        public GameObject ambushActors, gameOverPanel, fieldGuide;
        public RectTransform[] bandits;
        public CanvasGroup gameOverVisibility;
        public Button restart, returnToSelection, guideClose;
        public Image guideMap, strikeFlash;
        public AudioSource ambushSound;
        public int CurrentStage { get; private set; }
        public ReforgeRoadStage Current => stages != null && CurrentStage < stages.Length ? stages[CurrentStage] : null;
        public bool Ended { get; private set; }
        public bool Fading { get; private set; }
        public bool FieldGuideOpen => fieldGuide!=null&&fieldGuide.activeSelf;
        public bool BlocksGameplay => Fading||Ended||FieldGuideOpen;
        // The walker asks the journey, while each authored road stage owns its boundary.
        public bool CanManualAdvance(Vector2 candidate)=>Current==null||Current.CanManualAdvance(candidate);
        public string LastOutcome { get; private set; }
        public double LastRoutePlanMilliseconds { get; private set; }
        public int RoutePlanCount { get; private set; }
        private float nextCrossing, savedSpeed;
        private void Start()
        {
            if(walker!=null)walker.journey=this;
            if(restart!=null)restart.onClick.AddListener(()=>game.RestartRoadRun());
            if(returnToSelection!=null)returnToSelection.onClick.AddListener(()=>SceneManager.LoadScene("Select"));
            if(guideClose!=null)guideClose.onClick.AddListener(CloseFieldGuide);
        }
        public void Show(int node)
        {
            Ended=false;
            if(gameOverPanel!=null)gameOverPanel.SetActive(false);
            if(ambushActors!=null)ambushActors.SetActive(false);
            if(strikeFlash!=null)strikeFlash.color=Color.clear;
            if(walker!=null)
            {
                walker.picture.rectTransform.localEulerAngles=Vector3.zero;
                if(walker.companion!=null)walker.companion.rectTransform.localEulerAngles=Vector3.zero;
                walker.blocked=Fading;
            }
            CurrentStage=Mathf.Clamp(node,0,stages.Length-1);
            for(int i=0;i<stages.Length;i++)if(stages[i]!=null)stages[i].gameObject.SetActive(i==CurrentStage);
            navigation.RefreshRegions();
            if(Application.isPlaying&&Current!=null)walker.Teleport(Current.entry);
            if(Current!=null&&Current.landscape!=null){var click=Current.landscape.GetComponent<ReforgeWorldClick>();if(click!=null)click.walker=walker;}
            nextCrossing=Time.unscaledTime+.8f;
        }
        public void OpenFieldGuide()
        {
            if(Ended||travelling||fieldGuide==null)return;
            if(guideMap!=null&&Current!=null)guideMap.sprite=Current.landscape.sprite;
            fieldGuide.SetActive(true);fieldGuide.transform.SetAsLastSibling();walker.blocked=true;
        }
        public void CloseFieldGuide(){if(fieldGuide!=null)fieldGuide.SetActive(false);if(walker!=null&&!Fading&&!Ended)walker.blocked=false;}
        public bool TryInteract()
        {
            if(travelling||BlocksGameplay||Current==null||walker==null||walker.blocked)return false;
            var route=Current.NearestRoute(walker.Position);
            if(route!=null){Choose(route.branch);return true;}
            var exit=Current.NearestExit(walker.Position);
            if(exit!=null){Choose(exit.branch);return true;}
            return false;
        }
        private void Update()
        {
            if(Current==null||walker==null)return;
            bool available=!walker.blocked&&!travelling&&!BlocksGameplay&&!ReforgeTestBench.IsOpen&&!game.HasOpenOverlay;
            var nearest=available?Current.NearestRoute(walker.Position):null;
            if(Current.routeLabels!=null)foreach(var route in Current.routeLabels)
            {
                if(route==null)continue;
                bool active=route==nearest;route.SetRevealed(active);
                float proximity=1-Mathf.Clamp01(route.LabelDistance(walker.Position)/Mathf.Max(1,route.revealRadius));
                float strength=active?Mathf.Lerp(route.minimumCueVolume,route.maximumCueVolume,Mathf.SmoothStep(0,1,proximity)):0;
                route.Listen(strength,Mathf.Clamp((route.labelPoint.x-walker.Position.x)/450,-.8f,.8f));
            }
            var exit=available?Current.NearestExit(walker.Position):null;
            if(autoCrossing&&exit!=null&&CurrentStage<6&&Time.unscaledTime>nextCrossing)Choose(exit.branch);
            if(FieldGuideOpen&&Input.GetKeyDown(KeyCode.Escape))CloseFieldGuide();
        }
        public void Choose(int branch)
        {
            var stage=Current;
            if(travelling||BlocksGameplay||ReforgeTestBench.IsOpen||CurrentStage>=6||stage==null||branch<0||branch>=stage.exits.Length)return;
            travelling=true;RoutePlanCount++;var timer=System.Diagnostics.Stopwatch.StartNew();
            var route=stage.routeLabels!=null&&branch<stage.routeLabels.Length?stage.routeLabels[branch]:null;System.Collections.Generic.List<Vector2> path;
            bool found=navigation.TryRoadPath(walker.Position,route!=null?route.centreLine:null,stage.exits[branch],out path);timer.Stop();LastRoutePlanMilliseconds=timer.Elapsed.TotalMilliseconds;
            if(!found){LastOutcome="blocked-route";travelling=false;nextCrossing=Time.unscaledTime+1;if(route!=null)route.ReportBlocked();return;}
            game.Close();walker.blocked=false;walker.journey=this;savedSpeed=walker.speed;walker.speed=transitionSpeed;LastOutcome="travelling";
            if(!walker.FollowPath(path,null,true)){FinishTravel();return;}StartCoroutine(Travel(branch,stage.exits[branch]));
        }
        private IEnumerator Travel(int branch,Vector2 exit)
        {
            yield return null;
            float elapsed=0,stalled=0;Vector2 previous=walker.Position;int node=game.State.node;
            while(walker.IsWalking&&elapsed<35){
                if(!walker.blocked&&!ReforgeTestBench.IsOpen&&!DebugUnlockPanel.BlocksGameplayInput){elapsed+=Time.unscaledDeltaTime;if(Vector2.Distance(previous,walker.Position)>.1f){previous=walker.Position;stalled=0;}else stalled+=Time.unscaledDeltaTime;if(stalled>1.5f)break;}
                yield return null;
            }
            if(Vector2.Distance(walker.Position,exit)>12){LastOutcome="blocked-route";var route=Current.routeLabels!=null&&branch<Current.routeLabels.Length?Current.routeLabels[branch]:null;if(route!=null)route.ReportBlocked();FinishTravel();nextCrossing=Time.unscaledTime+1;yield break;}
            var selected=Current.routeLabels!=null&&branch<Current.routeLabels.Length?Current.routeLabels[branch]:null;
            if(node==3&&selected!=null&&selected.opensSecret)
            {
                // Complete the authored route first; collecting remains a separate player action.
                var discovered=game.Act("road.secret",0,null,false);
                if(discovered.success)
                {
                    Fading=true;walker.blocked=true;yield return Fade(1);
                    Show(game.State.node);LastOutcome="secret";yield return Fade(0);
                    FinishTravel();walker.blocked=false;game.Open("secret");yield break;
                }
            }
            bool correct=branch==ReforgeRules.RoadAnswers[node];
            bool ambush=!correct&&Random.value<ambushProbability;
            Fading=true;walker.blocked=true;
            if(ambush)
            {
                LastOutcome="ambush";game.ResolveRoadChoice(branch);Ended=true;
                yield return Ambush();FinishTravel();walker.blocked=true;yield break;
            }
            yield return Fade(1);
            LastOutcome=correct?"advance":"return-to-start";
            game.ResolveRoadChoice(branch);Show(game.State.node);
            yield return Fade(0);FinishTravel();walker.blocked=false;
        }
        private IEnumerator Ambush()
        {
            if(ambushActors!=null)ambushActors.SetActive(true);
            Vector2 feet=walker.Position;
            float elapsed=0;
            var data=DataSystem.instance;
            if(ambushSound!=null){ambushSound.volume=data==null?.8f:data.GetSettingsSFX()?data.GetSettingsVolume()*data.GetSettingsSoundVolume():0;ambushSound.Play();}
            while(elapsed<1.25f)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.SmoothStep(0,1,elapsed/1.0f);
                if(bandits!=null)for(int i=0;i<bandits.Length;i++)if(bandits[i]!=null)
                {
                    float direction=i%2==0?-1:1;
                    bandits[i].anchoredPosition=feet+new Vector2(Mathf.Lerp(direction*360,direction*68,t),Mathf.Sin(t*Mathf.PI*6)*7);
                    bandits[i].localScale=new Vector3(direction<0?-1:1,1,1);
                }
                if(elapsed>.7f)
                {
                    walker.picture.rectTransform.localEulerAngles=new Vector3(0,0,Mathf.Lerp(0,82,(elapsed-.7f)/.5f));
                    if(walker.companion!=null)walker.companion.rectTransform.localEulerAngles=new Vector3(0,0,-Mathf.Lerp(0,75,(elapsed-.7f)/.5f));
                    if(strikeFlash!=null)strikeFlash.color=new Color(.33f,.055f,.025f,Mathf.Clamp01(1-(elapsed-.7f)/.5f)*.5f);
                }
                yield return null;
            }
            if(strikeFlash!=null)strikeFlash.color=Color.clear;
            if(gameOverPanel!=null){gameOverPanel.SetActive(true);gameOverPanel.transform.SetAsLastSibling();}
            if(gameOverVisibility!=null)
            {
                gameOverVisibility.alpha=0;while(gameOverVisibility.alpha<1){gameOverVisibility.alpha+=Time.unscaledDeltaTime*2;yield return null;}
            }
        }
        private IEnumerator Fade(float alpha)
        {
            if(transitionCurtain==null)yield break;
            transitionCurtain.blocksRaycasts=true;transitionCurtain.transform.SetAsLastSibling();
            float start=transitionCurtain.alpha,elapsed=0;
            while(elapsed<transitionSeconds){elapsed+=Time.unscaledDeltaTime;transitionCurtain.alpha=Mathf.Lerp(start,alpha,elapsed/Mathf.Max(.01f,transitionSeconds));yield return null;}
            transitionCurtain.alpha=alpha;transitionCurtain.blocksRaycasts=alpha>0;
        }
        private void FinishTravel(){if(walker!=null){if(savedSpeed>0)walker.speed=savedSpeed;walker.ReleaseRoute(true);}savedSpeed=0;travelling=false;Fading=false;}
        private void OnDisable()
        {
            StopAllCoroutines();if(walker!=null)FinishTravel();travelling=false;Fading=false;
            if(transitionCurtain!=null){transitionCurtain.alpha=0;transitionCurtain.blocksRaycasts=false;}
        }
    }
}
