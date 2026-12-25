using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using U=DustBricks.Reforge.ReforgeUI;
namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private string seatFeedback="拖动上方宾客，放进对应桌前的空位。";
        public void PlaceGuest(int guest,int seat){var result=Act("seat.set",seat*4+guest,null,false);seatFeedback=result.message;RenderOverlay();}
        public void ReturnGuest(int guest){var result=Act("seat.remove",guest,null,false);seatFeedback=result.message;RenderOverlay();}
        public void GuestDropMissed(){seatFeedback="未放入席位，宾客已回到原处。";RenderOverlay();}
        public void CheckGuestSeats(){var result=Act("seat.check",0,null,false);seatFeedback=result.message;RenderOverlay();}
        private void RenderGuestSeating()
        {
            int used=0;for(int i=0;i<3;i++){int guest=State.values[5+i];if(guest<0)continue;if(guest>2||(used&(1<<guest))!=0){State.values[5+i]=-1;State.done[4]=false;}else used|=1<<guest;}
            var background=overlay.Find("全屏底图").GetComponent<Image>();
            if(U.Baking||!Application.isPlaying)
            {
                background.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-surface");background.type=Image.Type.Simple;background.color=Color.white;
                var close=overlay.Find("CloseOverlay").GetComponent<Image>();close.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-tile");close.type=Image.Type.Sliced;close.color=WaterStone;
            }
            U.Line(overlay,new Vector2(65,112),new Vector2(1850,112),new Color(.40f,.33f,.26f,.26f),2,"宾客页眉线");
            U.Text(overlay,"座次目标","将宾客安排到喜爱的菜肴前",650,36,780,48,29,WaterInk,true);
            int placed=0;for(int i=0;i<3;i++)if(State.values[5+i]>=0&&State.values[5+i]<3)placed++;
            U.Text(overlay,"座次现状",State.done[4]?"三位宾客已归席":"已入席 "+placed+" / 3   ·   拖回上方可撤下",650,83,800,30,21,U.Muted);
            var tray=U.Rect(content,"宾客等候区",95,0,1210,305);
            var seats=new RectTransform[3];
            string[] dishes={"table-steamed-cakes","table-fish","table-braised-pork"};
            for(int i=0;i<3;i++)
            {
                float x=155+i*410;
                var home=U.Panel(tray,"等候底座"+i,60+i*410,0,240,285,new Color(.80f,.70f,.53f,.11f));
                home.sprite=null;home.color=new Color(.80f,.70f,.53f,.11f);
                var seat=U.Panel(content,"宾客空位"+i,x,330,240,270,new Color(.87f,.80f,.66f));
                seat.sprite=Resources.Load<Sprite>("Reforge/Art/water-brick-tile");seat.type=Image.Type.Sliced;seat.color=new Color(.87f,.80f,.66f);
                seats[i]=seat.rectTransform;U.Outline(seat.transform,9,9,222,252,new Color(.37f,.29f,.19f,.55f),2);
                var empty=U.Text(seat.transform,"空位提示","待入席",22,108,196,44,27,U.Muted,false,TextAnchor.MiddleCenter);
                empty.gameObject.SetActive(State.values[5+i]<0||State.values[5+i]>2);
                var number=U.Text(seat.transform,"席位编号",new[]{"一","二","三"}[i],95,14,50,32,20,U.Muted,false,TextAnchor.MiddleCenter);number.gameObject.SetActive(empty.gameObject.activeSelf);
                U.Line(content,new Vector2(x+120,605),new Vector2(x+120,625),new Color(.43f,.32f,.20f,.42f),2,"桌席连线"+i);
                U.Art(content,"案几"+i,Resources.Load<Sprite>("Reforge/Art/KitchenTables/"+dishes[i]+"-cutout"),x-55,625,350,195,true);
            }
            U.Line(content,new Vector2(1300,10),new Vector2(1300,810),new Color(.40f,.33f,.26f,.22f),2,"宾客说明分隔");
            U.Text(content,"座次线索题签","对照拓片 · 安排坐席",1360,50,390,65,32,WaterInk,true);
            U.Text(content,"座次线索说明","三位来客，各有所好。\n\n先观察来客手中的物件，\n再对照拓片和桌上菜肴。\n\n将宾客拖入桌前的空位。\n拖到已有人坐的空位可换位。",1360,150,390,310,27,WaterInk);
            WaterButton(content,"SeatNote","对照拓片",1360,505,370,64,()=>Open("rubbing"),false,26);
            WaterButton(content,"InspectAside","观察三桌菜肴",1360,590,370,64,()=>Observe(4),false,26);
            WaterButton(content,"SeatGrain","观察随身物件",1360,675,370,64,()=>Observe(3),false,26);
            WaterButton(content,"NextBanquet","查看器物",1360,760,370,60,()=>Open("vessels"),false,26);
            string[] pictures={"farmer","courier","musician"};
            for(int i=0;i<3;i++)
            {
                int slot=-1;for(int s=0;s<3;s++)if(State.values[5+s]==i){slot=s;break;}
                float x=(slot<0?190+i*410:190+slot*410),y=slot<0?5:345;
                var token=U.Rect(content,"Guest"+i,x,y,170,250);
                var group=U.Component<CanvasGroup>(token.gameObject);group.blocksRaycasts=true;
                var hit=U.Panel(token,"人物拖拽热区",0,0,170,250,Color.clear);hit.sprite=null;hit.color=Color.clear;hit.raycastTarget=true;
                var portrait=U.Art(token,"宾客立绘",Resources.Load<Sprite>("Reforge/Art/KitchenGuests/pose-"+pictures[i]+"-body"),0,0,170,250,true);portrait.raycastTarget=true;
                RenderGuestHeldItem(token,i);
                U.Art(token,"持物前臂",Resources.Load<Sprite>("Reforge/Art/KitchenGuests/pose-"+pictures[i]+"-arms"),0,0,170,250,true).raycastTarget=false;
                var drag=U.Component<ReforgeGuestDrag>(token.gameObject);drag.game=this;drag.guest=i;drag.seats=seats;drag.tray=tray;
                var waiting=U.Text(tray,"等候状态"+i,"已入席",60+i*410,110,240,45,26,U.Muted,false,TextAnchor.MiddleCenter);waiting.gameObject.SetActive(slot>=0);
            }
            U.Line(content,new Vector2(30,838),new Vector2(1760,838),new Color(.40f,.33f,.26f,.22f),2,"宾客页脚线");
            WaterButton(content,"SeatReset","全部撤下",30,850,245,64,()=>{for(int i=0;i<3;i++)Act("seat.remove",i,null,false);seatFeedback="宾客已回到上方，可重新安排。";RenderOverlay();},false,26);
            U.Text(content,"座次反馈",seatFeedback,325,850,1090,70,24,WaterInk);
            WaterButton(content,"CheckSeats",State.done[4]?"座次已验证":"验证座次",1430,850,330,64,CheckGuestSeats,true,30);
        }
        public void AuthorGuestSeatsOnly()
        {
            var saved=State;bool previousBaking=U.Baking;bool previousTest=TestMode;
            DesignRoot=GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="画卷");
            U.Baking=true;TestMode=true;U.Begin();U.Font=art.bodyFont;U.TitleFont=art.titleFont;U.Surface=art.parchment;
            try{State=ReforgeRules.Create(2);screen="seats";detail=0;RenderOverlay();Close();}
            finally{State=saved;U.Baking=previousBaking;TestMode=previousTest;}
        }
    }
}
