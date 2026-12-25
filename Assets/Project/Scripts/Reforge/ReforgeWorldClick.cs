using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgeWorldClick : MonoBehaviour, IPointerClickHandler
    {
        public ReforgeWalker walker;
        public void OnPointerClick(PointerEventData e)
        {
            Vector2 p;var r=(RectTransform)transform;
            if(walker!=null&&RectTransformUtility.ScreenPointToLocalPointInRectangle(r,e.position,e.pressEventCamera,out p))walker.Go(p,null);
        }
    }
}
