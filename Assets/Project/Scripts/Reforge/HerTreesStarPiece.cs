using UnityEngine;
using UnityEngine.EventSystems;

namespace DustBricks.Reforge
{
    public sealed class HerTreesStarPiece : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public ReforgeGame game;
        public int pieceId;
        private RectTransform rect;
        private Vector2 dragOffset;
        private bool dragged;

        private void Awake() { rect = (RectTransform)transform; }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragged = false;
            Vector2 pointer = ReforgeUI.PointerDelta(transform, eventData.position);
            dragOffset = rect.anchoredPosition - pointer;
            transform.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            dragged = true;
            rect.anchoredPosition += ReforgeUI.PointerDelta(transform, eventData.delta);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (game != null) game.SnapHerTreesPiece(pieceId, rect.anchoredPosition, rect.localEulerAngles.z);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragged) return;
            rect.localEulerAngles += new Vector3(0, 0, 90);
            if (game != null) game.RotateHerTreesPiece(pieceId, rect.localEulerAngles.z);
        }
    }
}
