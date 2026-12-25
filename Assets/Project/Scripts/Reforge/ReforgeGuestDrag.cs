using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    [DisallowMultipleComponent]
    public sealed class ReforgeGuestDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
    {
        public ReforgeGame game;
        public int guest;
        public RectTransform[] seats;
        public RectTransform tray;
        private Vector2 origin;
        private CanvasGroup visibility;
        private Color[] colors;
        private bool dragging;
        public void OnBeginDrag(PointerEventData e)
        {
            origin=((RectTransform)transform).anchoredPosition;dragging=true;
            visibility=GetComponent<CanvasGroup>();visibility.blocksRaycasts=false;
            transform.SetAsLastSibling();colors=new Color[seats.Length];
            for(int i=0;i<seats.Length;i++)colors[i]=seats[i].GetComponent<Image>().color;
        }
        public void OnDrag(PointerEventData e)
        {
            if(!dragging)return;
            ((RectTransform)transform).anchoredPosition+=ReforgeUI.PointerDelta(transform,e.delta);
            for(int i=0;i<seats.Length;i++)seats[i].GetComponent<Image>().color=RectTransformUtility.RectangleContainsScreenPoint(seats[i],e.position,e.pressEventCamera)?new Color(.69f,.77f,.72f):colors[i];
        }
        public void OnEndDrag(PointerEventData e)
        {
            if(!dragging)return;Restore();
            for(int i=0;i<seats.Length;i++)if(RectTransformUtility.RectangleContainsScreenPoint(seats[i],e.position,e.pressEventCamera)){game.PlaceGuest(guest,i);return;}
            if(RectTransformUtility.RectangleContainsScreenPoint(tray,e.position,e.pressEventCamera)){game.ReturnGuest(guest);return;}
            ((RectTransform)transform).anchoredPosition=origin;game.GuestDropMissed();
        }
        public void OnCancel(BaseEventData e)
        {
            if(!dragging)return;Restore();((RectTransform)transform).anchoredPosition=origin;
        }
        private void Restore()
        {
            dragging=false;if(visibility!=null)visibility.blocksRaycasts=true;
            if(colors!=null)for(int i=0;i<seats.Length;i++)if(seats[i]!=null)seats[i].GetComponent<Image>().color=colors[i];
        }
        private void OnDisable(){if(dragging){Restore();((RectTransform)transform).anchoredPosition=origin;}}
    }
}
