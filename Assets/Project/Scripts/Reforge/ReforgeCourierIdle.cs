using UnityEngine;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    // This component changes only the courier picture, never its navigation transform.
    [RequireComponent(typeof(Image))]
    public sealed class ReforgeCourierIdle : MonoBehaviour
    {
        public Image picture;
        public ReforgeWalker walker;
        public Sprite idleSprite, movingSprite;
        [Min(0)] public float stopDelay=.08f;
        public bool IsTravelling { get; private set; }
        private Vector2 previous;
        private float movingUntil;
        private bool initialized;

        public void Bind(ReforgeWalker owner,ReforgeArtCatalog catalog)
        {
            walker=owner;if(picture==null)picture=GetComponent<Image>();
            if(catalog!=null)
            {
                if(catalog.courierIdle!=null)idleSprite=catalog.courierIdle;
                if(catalog.courierTravel!=null)movingSprite=catalog.courierTravel;
                else if(movingSprite==null&&catalog.actors.Length>2)movingSprite=catalog.actors[2];
            }
            if(idleSprite==null)idleSprite=Resources.Load<Sprite>("Reforge/Art/courier_idle");
            if(movingSprite==null)movingSprite=picture.sprite;
            picture.preserveAspect=true;picture.raycastTarget=false;ResetIdle();
        }
        public void ResetIdle()
        {
            if(picture==null)picture=GetComponent<Image>();if(picture==null)return;
            previous=picture.rectTransform.anchoredPosition;movingUntil=0;initialized=true;
            IsTravelling=false;if(idleSprite!=null)picture.sprite=idleSprite;
        }
        private void OnEnable(){initialized=false;}
        private void OnDisable(){ResetIdle();}
        private void LateUpdate(){UpdatePose(Time.unscaledTime);}
        private void UpdatePose(float now)
        {
            if(picture==null)picture=GetComponent<Image>();if(picture==null)return;
            if(!initialized){ResetIdle();return;}
            Vector2 current=picture.rectTransform.anchoredPosition;
            float delta=(current-previous).sqrMagnitude;previous=current;
            bool paused=DebugUnlockPanel.BlocksGameplayInput||ReforgeTestBench.IsOpen||
                (walker!=null&&(walker.blocked||(walker.journey!=null&&walker.journey.BlocksGameplay)));
            if(paused||delta>160*160)movingUntil=0;
            else if(delta>.01f)movingUntil=now+stopDelay;
            IsTravelling=!paused&&delta<=160*160&&now<movingUntil;
            Sprite frame=IsTravelling?movingSprite:idleSprite;
            if(frame!=null)picture.sprite=frame;
        }
    }
}
