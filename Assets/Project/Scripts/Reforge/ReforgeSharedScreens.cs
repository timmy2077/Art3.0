using System;
using UnityEngine;
namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private ReforgeUIContent uiContent;
        private ReforgeSharedUI sharedUI;
        public ReforgeUIContent UIContent
        {
            get
            {
                if(uiContent==null)uiContent=Resources.Load<ReforgeUIContent>("Reforge/UIContent");
                if(uiContent==null)throw new InvalidOperationException("请先迁移通用界面与内容数据。");
                return uiContent;
            }
        }
        private ReforgeUIContent.Chapter ChapterContent => UIContent.chapters[chapter-1];
        private Transform SharedOverlay(string name)
        {
            if(sharedUI==null)sharedUI=Resources.Load<ReforgeSharedUI>("Reforge/SharedUI");
            if(sharedUI==null)throw new InvalidOperationException("请先安装通用界面模板。");
            var instance=Instantiate(sharedUI.Find(name),DesignRoot,false);
            instance.name="界面_"+name+"_0";
            return instance.transform;
        }
    }
}
