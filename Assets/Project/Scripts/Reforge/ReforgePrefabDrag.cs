using UnityEngine;
using UnityEngine.EventSystems;

namespace DustBricks.Reforge
{
    public sealed class ReforgePrefabDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        private RectTransform rect;

        private void Awake() { rect = (RectTransform)transform; }
        private void Start()
        {
            var selectable = GetComponent<UnityEngine.UI.Selectable>();
            if (selectable != null) selectable.transition = UnityEngine.UI.Selectable.Transition.None;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (rect == null) rect = (RectTransform)transform;
            transform.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            rect.anchoredPosition += ReforgeUI.PointerDelta(transform, eventData.delta);
        }
    }
}
