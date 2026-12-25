using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgeSafeArea : MonoBehaviour
    {
        private Rect previous;
        private void Update()
        {
            Rect a=Screen.safeArea;if(a==previous)return;previous=a;var r=(RectTransform)transform;
            r.anchorMin=new Vector2(a.x/Screen.width,a.y/Screen.height);r.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);r.offsetMin=r.offsetMax=Vector2.zero;
        }
    }
}
