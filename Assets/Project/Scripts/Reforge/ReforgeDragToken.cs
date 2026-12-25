using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgeDragToken : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Vector2 target;
        public float tolerance = 65;
        public Action snapped;
        public Action failed;
        private Vector2 origin;
        private Canvas canvas;
        public void OnBeginDrag(PointerEventData e) { origin=((RectTransform)transform).anchoredPosition; canvas=GetComponentInParent<Canvas>(); }
        public void OnDrag(PointerEventData e) { ((RectTransform)transform).anchoredPosition+=ReforgeUI.PointerDelta(transform,e.delta); }
        public void OnEndDrag(PointerEventData e)
        {
            var r=(RectTransform)transform;
            if(Vector2.Distance(r.anchoredPosition,target)<=tolerance){r.anchoredPosition=target;snapped?.Invoke();}
            else{r.anchoredPosition=origin;failed?.Invoke();}
        }
    }
}
