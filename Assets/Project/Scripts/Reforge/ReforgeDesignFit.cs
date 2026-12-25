using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DustBricks.Reforge
{
    public sealed class ReforgeDesignFit : MonoBehaviour
    {
        private void LateUpdate()
        {
            var rect=(RectTransform)transform;var parent=(RectTransform)transform.parent;
            rect.sizeDelta=new Vector2(1920,1080);float scale=Mathf.Min(parent.rect.width/1920f,parent.rect.height/1080f);
            rect.localScale=new Vector3(Mathf.Max(.01f,parent.rect.width/1920f),Mathf.Max(.01f,parent.rect.height/1080f),1);rect.anchoredPosition=Vector2.zero;
        }
    }
}
