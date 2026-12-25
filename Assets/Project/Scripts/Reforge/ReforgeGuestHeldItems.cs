using UnityEngine;
using UnityEngine.UI;
using U=DustBricks.Reforge.ReforgeUI;
namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private void RenderGuestHeldItem(RectTransform token,int guest)
        {
            // The prop sits between the repaired torso and the original, reposed forearms.
            // All three layers use the same 512 x 768 authoring canvas.
            const float scale=250f/768f;
            Color ink=new Color(.25f,.17f,.09f),wood=new Color(.62f,.43f,.24f);
            var item=U.Rect(token,"随身物件",100*scale,30*scale,512,768);item.localScale=Vector3.one*scale;
            if(guest==0)
            {
                U.Line(item,new Vector2(42,205),new Vector2(-12,646),ink,8,"木柄外沿");
                U.Line(item,new Vector2(42,205),new Vector2(-12,646),wood,4.2f,"木柄纹理");
                U.Line(item,new Vector2(-11,633),new Vector2(-60,642),ink,18,"耕具铁刃");
                U.Line(item,new Vector2(-60,642),new Vector2(-70,667),ink,12,"耕具刃尖");
                U.Line(item,new Vector2(-12,634),new Vector2(-60,643),new Color(.45f,.39f,.29f),8,"铁刃亮边");
                U.Line(item,new Vector2(-20,612),new Vector2(4,612),ink,4,"绑绳甲");
                U.Line(item,new Vector2(-21,622),new Vector2(3,622),ink,4,"绑绳乙");
            }
            else if(guest==1)
            {
                var tube=U.Rect(item,"束绳信筒",118,296,43,146);
                var body=U.Panel(tube,"筒身",3,11,37,124,new Color(.77f,.59f,.35f));body.sprite=null;body.color=new Color(.77f,.59f,.35f);
                U.Outline(tube,3,11,37,124,ink,3.4f);
                U.Line(tube,new Vector2(10,19),new Vector2(10,127),wood,2,"竹筒纹甲");
                U.Line(tube,new Vector2(33,19),new Vector2(33,127),wood,2,"竹筒纹乙");
                U.Ring(tube,new Vector2(21,11),19,ink,3);
                U.Line(tube,new Vector2(1,49),new Vector2(42,49),ink,4,"缚绳上");
                U.Line(tube,new Vector2(1,58),new Vector2(42,58),ink,3,"缚绳下");
                U.Line(tube,new Vector2(21,49),new Vector2(50,88),ink,3,"绳尾");
                U.Ring(tube,new Vector2(21,54),6,U.Rust,4);
            }
            else
            {
                var qin=U.Rect(item,"多弦木琴",83,222,76,365);
                var body=U.Panel(qin,"琴身",5,15,66,332,new Color(.65f,.45f,.25f));body.sprite=null;body.color=new Color(.65f,.45f,.25f);
                U.Outline(qin,5,15,66,332,ink,4);
                U.Line(qin,new Vector2(5,15),new Vector2(18,2),ink,4,"琴首左");
                U.Line(qin,new Vector2(18,2),new Vector2(58,2),ink,4,"琴首顶");
                U.Line(qin,new Vector2(58,2),new Vector2(71,15),ink,4,"琴首右");
                U.Line(qin,new Vector2(8,37),new Vector2(68,37),ink,5,"上岳山");
                U.Line(qin,new Vector2(8,319),new Vector2(68,319),ink,5,"下承露");
                for(int stringId=0;stringId<7;stringId++)
                {
                    float x=14+stringId*8;U.Line(qin,new Vector2(x,36),new Vector2(x,320),new Color(.96f,.83f,.57f),2,"琴弦"+stringId);
                    U.Line(qin,new Vector2(x,9),new Vector2(x,23),ink,3,"弦轸"+stringId);
                }
                U.Line(qin,new Vector2(16,335),new Vector2(60,335),ink,3,"琴尾");
            }
        }
    }
}
