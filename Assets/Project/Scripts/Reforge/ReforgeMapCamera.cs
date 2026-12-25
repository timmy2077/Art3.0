using UnityEngine;
namespace DustBricks.Reforge
{
    public sealed class ReforgeMapCamera:MonoBehaviour
    {
        public RectTransform map,viewport;public ReforgeWalker player;
        public void Follow(){if(map==null||viewport==null||player==null)return;Vector2 p=player.Position;float x=Mathf.Clamp(viewport.rect.width*.5f-p.x,viewport.rect.width-map.rect.width,0),y=Mathf.Clamp(-viewport.rect.height*.56f-p.y,0,map.rect.height-viewport.rect.height);map.anchoredPosition=new Vector2(x,y);}
        private void LateUpdate(){Follow();}
    }
}
