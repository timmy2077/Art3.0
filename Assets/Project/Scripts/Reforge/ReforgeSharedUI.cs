using System;
using UnityEngine;
namespace DustBricks.Reforge
{
    public sealed class ReforgeSharedUI : ScriptableObject
    {
        [Serializable] public sealed class Template
        {
            public string screen;
            public GameObject prefab;
        }
        public Template[] templates;
        public GameObject chapterSettings;
        public GameObject investigationLabel;
        public GameObject[] secretPuzzles;
        public static bool Contains(string screen)
        {
            switch(screen)
            {
                case "pause":case "settings":case "collection":case "newgame":case "name":
                case "art":case "evidence":case "dialogue":case "journal":case "hint":return true;
                default:return false;
            }
        }
        public GameObject Find(string screen)
        {
            foreach(var item in templates)if(item.screen==screen)return item.prefab;
            throw new InvalidOperationException("缺少通用界面模板："+screen);
        }
    }
}
