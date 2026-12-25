using UnityEngine;
using UnityEngine.UI;
using U = DustBricks.Reforge.ReforgeUI;

namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private void IdentityPuzzle()
        {
            U.Text(content,"身份说明","先选姓名或身份，再放到人物下方。家书、主人席、衣纹和动作能够相互印证。",0,0,1700,80,29);
            for(int i=0;i<4;i++){
                int role=i;U.Button(content,"PersonName"+i,ReforgeRules.People[i],i*425,90,400,65,()=>{selected=role;RenderOverlay();},selected==i,30);
                U.Art(content,"身份画像"+i,art.memoryPeople[i],i*425+25,190,350,260);
                string caption=State.values[i]>=0&&State.values[i]<4?ReforgeRules.People[State.values[i]]:"放入身份假设";
                int person=i;U.Button(content,"PersonSlot"+i,caption,i*425,485,400,70,()=>{if(selected<0){Toast("先选择上方的姓名或身份牌。");return;}Act("identity.set",person*4+selected);},false,28);
                U.Text(content,"人物细节"+i,new[]{"车厢中人 · 断燕衣纹","收信人 · 双结带","持筒人 · 递信袋","执缰人 · 短衣袖纹"}[i],i*425+10,440,390,40,23,U.Muted,false,TextAnchor.MiddleCenter);
            }
            U.Button(content,"IdentityEvidence","并排查验身份线索",0,590,820,70,()=>Open("memoryscene",0));
            U.Button(content,"IdentityCheck","验证人物身份",880,590,820,70,()=>Act("identity.check"),true,30);
        }
        private void MemoryScene()
        {
            string[] captions={"车马画中，归来者坐在车厢里，御者执缰。衣纹、信筒和车轮的细节可以放大对照。","内院里，信件正从驿使手中递给阿宁。备宴案上的器物与家书，留下事件关系。","厅堂留着空席。主人席残字、人物小像、食物和挂在门边的外衣，能与其他画面互证。"};
            U.Art(content,"记忆画面",detail==0?art.mainBricks[4]:detail==1?art.backgrounds[4]:art.mainBricks[1],0,0,1080,410);
            if(detail==1){U.Art(content,"递信人物",art.memoryPeople[2],150,130,240,300);U.Art(content,"接信人物",art.memoryPeople[1],620,130,240,300);}
            U.Text(content,"场景观察",captions[detail],1140,20,560,215,29);
            int[][] clues={new[]{0,1,4,5},new[]{0,2,3,6},new[]{1,2,7,8}};
            for(int i=0;i<4;i++){int e=clues[detail][i];U.Button(content,"MemoryEvidence"+e,UIContent.chapters[4].evidence[e].title,1140,260+i*85,560,65,()=>Observe(e),false,27);}
            for(int i=0;i<3;i++){int scene=i;U.Button(content,"MemoryTab"+i,new[]{"车马归途","内院送信","厅堂家宴"}[i],i*365,465,340,65,()=>Open("memoryscene",scene),detail==i,28);}
            U.Button(content,"MemoryToIdentity","打开身份板",0,575,515,70,()=>Open("identity"));U.Button(content,"MemoryToTimeline","打开事件板",555,575,515,70,()=>Open("timeline"));
        }
        private void TimelinePuzzle()
        {
            U.Text(content,"事件规则","先选事件，再选择一个阶段。同一阶段可放多个事件。只判断有证据支持的先后关系。",0,0,1700,80,28);
            string[] names={"车行","送信","备宴","归来","开宴"};
            for(int i=0;i<5;i++){int item=i;U.Button(content,"EventPick"+i,names[i],i*340,90,315,65,()=>{selected=item;RenderOverlay();},selected==i,30);}
            for(int level=0;level<4;level++){
                int stage=level;float x=level*425;U.Panel(content,"阶段纸"+level,x,205,400,290,new Color(.91f,.81f,.61f));U.Outline(content,x,205,400,290,U.LineColor,3);
                U.Text(content,"阶段标题"+level,"阶段 "+(level+1),x+20,220,360,45,30,U.Ink,true,TextAnchor.MiddleCenter);
                string stack="";for(int i=0;i<5;i++)if(State.values[10+i]==level)stack+=(stack.Length>0?"\n":"")+names[i];
                U.Text(content,"阶段事件"+level,stack.Length==0?"可以并行发生":stack,x+25,285,350,180,32,stack.Length==0?U.Muted:U.Rust,true,TextAnchor.MiddleCenter);
                U.Button(content,"EventStage"+level,"放入此阶段",x,510,400,65,()=>{if(selected<0){Toast("先选一张事件牌。");return;}Act("event.set",selected*4+stage);},false,27);
            }
            U.Button(content,"TimelineClues","对照事件证据",0,595,800,65,()=>Open("memoryscene",1));U.Button(content,"TimelineCheck","验证两条生活线",875,595,800,65,()=>Act("event.check"),true);
        }
        private void MemoryRestore()
        {
            if(!State.done[0]||!State.done[1]){
                U.Text(content,"复原前提","先让人物身份与事件关系得到证据支持。残画的动作需要这些结论才能接续。",70,50,1550,180,35);
                U.Button(content,"RestoreIdentity","查看身份板",80,330,650,80,()=>Open("identity"),true);U.Button(content,"RestoreTimeline","查看事件板",900,330,650,80,()=>Open("timeline"));return;
            }
            int stage=Mathf.Clamp(State.values[20],0,3);
            if(stage==3){U.Art(content,"团圆庭院",art.backgrounds[4],20,0,1100,610);U.Art(content,"归来的景和",art.memoryPeople[0],645,140,150,220);U.Art(content,"等候的阿宁",art.memoryPeople[1],845,130,140,240);U.Art(content,"送达家书的驿使",art.memoryPeople[2],220,325,170,240);U.Text(content,"相逢题记","家书送达，归人入席。",545,490,550,70,34,U.Ink,true);U.Text(content,"终章句","驿使送信，家人备宴。\n\n归途与等候在此相逢，\n一场家宴终于完整重现。",1200,50,500,300,35,U.Ink,true);U.Button(content,"FinalRestoration","收录最后一幅主砖",1190,470,510,85,()=>Open("restore"),true);return;}
            string[] titles={"车马归来","内院送信","厅堂家宴"};U.Text(content,"复原场景",titles[stage]+"  "+(stage+1)+" / 3",0,0,1100,65,36,U.Ink,true);
            U.Art(content,"动作残画",stage==0?art.mainBricks[4]:stage==1?art.backgrounds[4]:art.mainBricks[1],0,90,1090,440);
            for(int i=0;i<4;i++){int actor=i;U.Button(content,"RestorePerson"+i,ReforgeRules.People[i],1170,20+i*80,520,60,()=>{selected=actor;RenderOverlay();},selected==i,28);}
            string[][] locations={new[]{"车前 · 缰绳末端","车厢 · 断燕衣纹"},new[]{"递信的手势","双结带 · 接信手势"},new[]{"题有姓名的主人席","家书旁的等候席"}};
            for(int i=0;i<2;i++){
                int slot=stage*2+i;int placed=State.values[30+slot];string name=placed>=0&&placed<4?ReforgeRules.People[placed]:"人物尚未归位";
                U.Button(content,"RestoreLocation"+i,locations[stage][i]+"\n"+name,i*550,555,525,100,()=>{if(selected<0){Toast("先选择一位人物。");return;}Act("scene.place",slot*4+selected);},false,26);
            }
            U.Text(content,"复原提醒","人物位置由已经调查过的动作、衣纹与称谓约束。放下后核对连接。",1170,360,520,160,29);
            U.Button(content,"RestoreSceneCheck","接续这一幅画",1170,550,520,85,()=>Act("scene.check"),true,29);
        }
    }
}
