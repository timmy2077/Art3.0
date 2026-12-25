using System;
using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    // Shared layout nodes always receive the current content, including values equal to the seed.
    [DisallowMultipleComponent]
    public sealed class ReforgeSharedView : MonoBehaviour
    {
        public static void EnsureEvidenceRow(RectTransform list,int index)
        {
            string name="Evidence"+index;
            if(list.Find(name)!=null)return;
            // Reuse the authored row layout when the data contains more entries than the initial chapter.
            var prototype=list.GetComponentInChildren<Button>(true);
            if(prototype==null)throw new InvalidOperationException("手记模板缺少证据行。");
            var row=Instantiate(prototype.gameObject,list,false);row.name=name;
            var node=row.GetComponent<ReforgeViewNode>();node.binding=name+"#0";
        }
    }
}
