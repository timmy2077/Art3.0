using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgeZoom : MonoBehaviour, IDragHandler, IScrollHandler
    {
        private float scale=1;
        public void OnDrag(PointerEventData e){if(scale>1)((RectTransform)transform).anchoredPosition+=ReforgeUI.PointerDelta(transform,e.delta);}
        public void OnScroll(PointerEventData e){Set(scale+e.scrollDelta.y*.15f);}
        public void Set(float value){scale=Mathf.Clamp(value,1,4);transform.localScale=Vector3.one*scale;if(scale==1)((RectTransform)transform).anchoredPosition=Vector2.zero;}
        private void Update(){if(Input.touchCount==2){Touch a=Input.GetTouch(0),b=Input.GetTouch(1);float before=((a.position-a.deltaPosition)-(b.position-b.deltaPosition)).magnitude;if(before>1)Set(scale*(a.position-b.position).magnitude/before);}}
    }
}
