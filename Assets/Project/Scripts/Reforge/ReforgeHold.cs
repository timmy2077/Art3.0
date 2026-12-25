using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgeHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Vector2 direction;
        public ReforgeWalker walker;
        public void OnPointerDown(PointerEventData e) { if(walker!=null)walker.touch=direction; }
        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { Release(); }
        private void OnDisable() { Release(); }
        private void Release(){if(walker!=null)walker.touch=Vector2.zero;}
    }
}
