using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using U=DustBricks.Reforge.ReforgeUI;
public static class ReforgeSharedUIVerification
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static void Set(ReforgeGame game,string field,object value){typeof(ReforgeGame).GetField(field,Private).SetValue(game,value);}
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    private static RectTransform Render(ReforgeGame game,string screen,int detail=0)
    {
        Set(game,"screen",screen);Set(game,"detail",detail);
        try{typeof(ReforgeGame).GetMethod("RenderOverlay",Private).Invoke(game,null);}
        catch(TargetInvocationException e){throw new InvalidOperationException("Render "+game.chapter+"/"+screen+"/"+detail,e.InnerException);}
        return (RectTransform)typeof(ReforgeGame).GetField("overlay",Private).GetValue(game);
    }
    private static T Node<T>(Transform root,string name) where T:Component{return root.GetComponentsInChildren<T>(true).Single(t=>t.name==name);}
    public static void Run()
    {
        string output=ReforgeSharedUITools.Output;Directory.CreateDirectory(output);
        bool oldTest=ReforgeGame.TestMode,oldStrict=U.StrictValidation,oldBaking=U.Baking;
        var report=new List<string>();int renders=0;
        try
        {
            ReforgeGame.TestMode=true;U.Baking=false;U.StrictValidation=true;
            var library=Resources.Load<ReforgeSharedUI>("Reforge/SharedUI");var data=Resources.Load<ReforgeUIContent>("Reforge/UIContent");
            Require(library!=null&&library.templates.Length==10,"Expected ten shared templates");
            Require(data!=null&&data.artworks.Length==10&&data.chapters.Length==5,"Content missing");
            Require(data.chapters.Sum(c=>c.evidence.Length)==38,"Evidence content lost");
            foreach(var entry in library.templates)Require(entry.prefab!=null&&entry.prefab.GetComponent<ReforgeSharedView>()!=null,"Invalid template "+entry.screen);
            foreach(string id in new[]{"Index","Level1","Level2","Level3","Level4","Level5"})
            {
                var root=PrefabUtility.LoadPrefabContents("Assets/Project/Prefabs/Reforged/"+id+".prefab");
                try
                {
                    var game=root.GetComponent<ReforgeGame>();var design=root.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="画卷");
                    Require(!design.Cast<Transform>().Any(t=>ReforgeSharedUITools.IsSharedName(t.name)),"Repeated local UI remains: "+id);
                    typeof(ReforgeGame).GetProperty("DesignRoot").GetSetMethod(true).Invoke(game,new object[]{design});
                    var state=ReforgeRules.Create(game.chapter);Set(game,"<State>k__BackingField",state);
                    U.Font=game.art.bodyFont;U.TitleFont=game.art.titleFont;U.Surface=game.art.parchment;
                    RectTransform first=null;
                    for(int cycle=0;cycle<2;cycle++)for(int i=9;i>=0;i--)
                    {
                        var view=Render(game,"art",i);renders++;
                        if(first==null)first=view;Require(view==first,"Artwork allocated per item");
                        Require(Node<Image>(view,"可缩放砖画").sprite==data.artworks[i].picture,"Wrong artwork");
                        Require(Node<Text>(view,"近景标题").text==data.artworks[i].title,"Wrong artwork title");
                        Require(Node<Text>(view,"图片说明").text==data.artworks[i].description,"Wrong artwork description");
                        Require(Node<ReforgeZoom>(view,"可缩放砖画").transform.localScale==Vector3.one,"Zoom leaked between artworks");
                        Node<Button>(view,"ZoomIn").onClick.Invoke();Require(Node<ReforgeZoom>(view,"可缩放砖画").transform.localScale.x==2,"Zoom callback not rebound");
                    }
                    if(!game.home&&!game.menu)
                    {
                        RectTransform evidenceView=null;
                        foreach(bool complete in new[]{false,true,false})
                        {
                            state.done[3]=complete;
                            for(int i=data.chapters[game.chapter-1].evidence.Length-1;i>=0;i--)
                            {
                                var evidence=data.chapters[game.chapter-1].evidence[i];var view=Render(game,"evidence",i);renders++;
                                if(evidenceView==null)evidenceView=view;Require(evidenceView==view,"Evidence allocated per item");
                                string expected=game.chapter==2&&i==5&&!complete?"旧签墨色已淡，刻痕尚在。覆上薄纸，用冷炭轻拓后才能读到完整内容。":evidence.body;
                                Require(Node<Text>(view,"原始证据").text==expected,"Wrong evidence body");
                                Require(Node<Text>(view,"近景标题").text==evidence.title,"Wrong evidence title");
                                Require(Node<Image>(view,"证据关联图").sprite==evidence.picture,"Wrong evidence image");
                                bool gallery=game.chapter==4&&i>=3&&i<=6;
                                Require(Node<Button>(view,gallery?"EvidenceGallery":"EvidenceBackPuzzle").gameObject.activeSelf,"Wrong evidence return button");
                            }
                        }
                        var dialogue=Render(game,"dialogue");renders++;
                        Require(Node<Text>(dialogue,"对话内容").text==data.chapters[game.chapter-1].dialogue,"Wrong dialogue");
                        Require(Node<Image>(dialogue,"说话者").sprite==data.chapters[game.chapter-1].portrait,"Wrong speaker image");
                        Node<Button>(dialogue,"DialogueContinue").onClick.Invoke();Require(!game.HasOpenOverlay,"Dialogue close callback");
                        for(int pass=0;pass<3;pass++)
                        {
                            for(int i=0;i<state.seen.Length;i++)state.seen[i]=pass==1||pass==2&&i%2==0;
                            var journal=Render(game,"journal");renders++;
                            for(int i=0;i<data.chapters[game.chapter-1].evidence.Length;i++)
                            {
                                var button=Node<Button>(journal,"Evidence"+i);Require(button.gameObject.activeSelf==state.seen[i],"Stale journal entry");
                                if(state.seen[i])Require(Node<Text>(button.transform,"Label").text==data.chapters[game.chapter-1].evidence[i].title,"Wrong journal label");
                            }
                        }
                        if(game.chapter==1)
                        {
                            var original=data.chapters[0].evidence;
                            try
                            {
                                data.chapters[0].evidence=original.Concat(Enumerable.Range(0,12-original.Length).Select(i=>new ReforgeUIContent.Evidence{title="新增证据"+i,body="数据新增内容"+i,picture=original[0].picture})).ToArray();
                                state.seen[11]=true;var expanded=Render(game,"journal");renders++;
                                Require(Node<Button>(expanded,"Evidence11").gameObject.activeSelf,"Journal cannot grow with data");
                                var view=Render(game,"evidence",11);renders++;
                                Require(Node<Text>(view,"近景标题").text==data.chapters[0].evidence[11].title,"New evidence requires another prefab");
                            }
                            finally{data.chapters[0].evidence=original;state.seen[11]=false;}
                        }
                        for(int i=0;i<3;i++){Set(game,"hintLevel",i);Render(game,"hint");renders++;}
                    }
                    foreach(string screen in new[]{"pause","settings","collection"}){Render(game,screen);renders++;}
                    if(game.home){Render(game,"name");Render(game,"newgame");renders+=2;}
                    ReforgeGame.TestMode=false;var collection=Render(game,"collection");renders++;ReforgeGame.TestMode=true;
                    Render(game,"art",0);renders++;
                    Require(design.Cast<Transform>().Count(t=>t.name=="界面_art_0")==1,"Multiple artwork roots");
                    Require(design.Cast<Transform>().Count(t=>t.name.StartsWith("界面_evidence_"))<=1,"Multiple evidence roots");
                    report.Add("PASS "+id+": shared templates, repeated data switching, zoom reset, bindings and callbacks");
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            report.Add("PASS "+renders+" strict renders; 10 artwork records; 38 evidence records; 5 dialogue records; 10 shared templates.");
            File.WriteAllLines(output+"/PASS.txt",report);Debug.Log(string.Join("\n",report));
        }
        catch(Exception e){File.WriteAllText(output+"/FAILED.txt",e.ToString());throw;}
        finally{ReforgeGame.TestMode=oldTest;U.StrictValidation=oldStrict;U.Baking=oldBaking;U.Begin();}
    }
}
