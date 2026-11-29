#if COURTX_QUEST || UNITY_EDITOR
using System;
using UnityEngine;

namespace CourtX
{
    public sealed partial class FiveQuestBoard
    {
        readonly Color Paper = new Color(.99f,.985f,.96f), Card = Color.white;
        readonly Color Muted = new Color(.20f,.30f,.25f), Border = new Color(.50f,.58f,.52f);
        readonly Color Floor = new Color(.12f,.26f,.20f);
        string HudModeLabel => GripLayout ? "场上显示 · 按住 Grip" : "场上显示 · 常显";
        static readonly Color Ink = new Color(.075f,.16f,.13f), Green = new Color(.15f,.32f,.24f), Accent = FiveCourtView.Accent;
        static Rect R(float x,float y,float w,float h) => new Rect(x,y,w,h);
        void Box(float x,float y,float w,float h,Color c) => panel.Box(R(x,y,w,h),c);
        void Label(float x,float y,float w,float h,string s,int size=18) => panel.Text(R(x,y,w,h),s,size,Ink);
        void Note(float x,float y,float w,float h,string s,int size=16) => panel.Text(R(x,y,w,h),s,size,Muted);

        void Hit(Rect r, Command c, int index=0) => zones.Add(new Zone {bounds=r,command=c,index=index});

        void Button(float x,float y,float w,float h,string label,Command command,int index=0,bool active=false,bool enabled=true)
        {
            var r=R(x,y,w,h);
            if (enabled) Hit(r,command,index);
            bool hot=enabled && overPanel && r.Contains(cursor);
            var bg=active?Green:Card;
            if (hot) bg=Color.Lerp(bg,active?Accent:Green,.23f);
            panel.Box(r,hot?Green:Border);
            panel.Box(R(x+1.5f,y+1.5f,w-3,h-3),enabled?bg:Paper);
            panel.Text(R(x+4,y+1,w-8,h-2),label,17,enabled?(active?Card:Ink):Muted,true);
        }

        void Draw()
        {
            nextRefresh=Time.unscaledTime+1f/30;
            zones.Clear(); panel.Clear();
            Box(0,0,FiveQuestPanel.Width,FiveQuestPanel.Height,Paper);
            if (help) DrawHelp();
            else if (menu && game.HasPausedPractice) DrawPause();
            else
            {
                menu=false;
                DrawTabs();
                if (game.Page==2) DrawDrill();
                else if (game.Page==1 && game.History.Count==0) DrawEmptyHistory();
                else if (game.Board.Record!=null) DrawTactics();
                string status=string.IsNullOrEmpty(game.Message)?game.Board.Notice:game.Message;
                Note(18,802,game.SavePending?946:1160,25,status,15);
                if (game.SavePending) Button(964,791,218,33,"重试保存待存回合",Command.Retry);
            }
            panel.Flush();
        }

        void DrawTabs()
        {
            Label(18,14,123,38,"COURTX.",27);
            Button(143,13,134,44,"战术板",Command.Tactics,active:game.Page==0);
            Button(289,13,134,44,"即时演练",Command.Drill,active:game.Page==2);
            Button(434,13,134,44,"即时回放",Command.Replay,active:game.Page==1);
            Button(579,13,209,44,HudModeLabel,Command.ToggleHud);
            if (game.HasPausedPractice) Button(797,13,214,44,"暂停的回合",Command.PausedMenu);
            Button(1024,13,158,44,"使用指引",Command.Help);
            Box(18,67,1164,1,Border);
        }

        void DrawHelp()
        {
            Label(62,63,950,44,"使用指引",31);
            Box(62,124,1076,1,Border);
            Label(62,164,160,36,"战术板",23);
            Label(250,164,852,91,"用右手指向按钮，按下并放开右手 Trigger (RT) 选择。用上下按钮或右摇杆切换回放记录。",22);
            Label(250,258,852,91,"点「暂停」停在当前时刻。指向球员，按住 RT 拖动。指向时间轴并按住 RT 可回看任意时刻。",22);
            Label(62,388,160,36,"场上移动",23);
            Label(250,388,852,102,"推动右摇杆时，看向的方向定为前方。跑动中可以转头观察。用右手指向队友或篮筐，按 RT 传球或投篮。",22);
            Label(250,493,852,92,"有跑位目标时，按 A 辅助跑位。按 B 暂停，暂停后可继续、重新组织或结束回合。",22);
            if (GripLayout)
                Label(250,590,852,78,"场上用右手中指按住 Grip 查看队员站位、球权和行动指引，放开后收起。",22);
            else
                Label(250,590,852,78,"左上是队员站位，右上是角色，下方是球权和行动指引。",22);
            Button(62,678,230,56,"返回",Command.Back,active:true);
        }

        void DrawPause()
        {
            var s=game.Live;
            Label(74,83,1000,55,game.IsDrill?"演练已暂停":"练习已暂停",33);
            Label(74,170,1000,52,"我控 "+FiveRules.Number(s.controlled)+" "+FiveRules.Roles[s.controlled]+"   /   "+s.time.ToString("F1")+" 秒",23);
            Box(74,250,1052,1,Border);
            Button(74,308,314,63,"继续本轮",Command.Resume,active:true);
            bool canInterrupt=s.flight?.shot!=true;
            if (!game.IsDrill)
            {
                Button(415,308,314,63,"重新组织战术",Command.Call,enabled:canInterrupt);
                Button(756,308,314,63,"重新开始练习",Command.Restart,enabled:canInterrupt);
            }
            Button(74,404,314,63,"结束本轮并看回放",Command.Finish,enabled:canInterrupt);
            Button(415,404,314,63,"返回战术板",Command.Tactics);
            Button(756,404,314,63,"使用指引",Command.Help);
            Button(74,496,314,56,HudModeLabel,Command.ToggleHud);
            if (!GripLayout) Button(415,496,314,56,"调整场上布局",Command.EditLayout);
            Note(74,573,970,82,"按 B 继续暂停的回合。",20);
        }

        void DrawEmptyHistory()
        {
            Label(84,226,1024,64,"第一轮练习结束后，回放会出现在这里。",28);
            Label(84,318,1024,75,"暂停后选择「结束本轮并看回放」，或完成一轮即时演练。",21);
            Button(84,464,282,55,"返回战术板",Command.Tactics,active:true);
        }

        void DrawDrill()
        {
            Box(47,118,1106,572,Card);
            bool finished=FiveDrill.IsFinished(game.Live);
            bool paused=game.HasPausedPractice && game.IsDrill;
            Label(91,189,536,66,finished?"即时演练 · 回合结果":paused?"演练已暂停":"即时演练",30);
            string prompt=finished?FiveDrill.Summary(game.Live):paused
                ?"我控 "+FiveRules.Number(game.Live.controlled)+" "+FiveRules.Roles[game.Live.controlled]+"。继续后回到暂停时的位置。"
                :"每轮随机抽取一个回合并分配角色。观察队友和防守人的位置，自己决定如何处理球。";
            Label(91,274,466,152,prompt,22);
            Button(229,444,242,56,paused?"继续本轮":finished?"下一轮即时演练":"开始演练",paused?Command.Resume:Command.StartDrill,active:true);
            if (finished) Button(229,520,242,52,"查看本轮回放",Command.ResultReplay);
            if (paused) Button(229,520,242,52,"开始新一轮",Command.StartDrill);
            Note(91,606,491,66,"右摇杆移动。指向队友或篮筐，按 RT 出球。",18);
            var box=R(605,150,520,504);
            panel.Box(box,Floor);
            var scaled=R(619,171,492,459.2f);
            panel.Court(scaled);
        }

        void DrawTactics()
        {
            if (game.Page==0) DrawSettings();
            else DrawHistory();
            var b=game.Board;
            bool drillReplay=game.Page==1 && b.TimelineRecord.IsDrill;
            Box(253,78,682,554,Floor);
            string title=drillReplay?"即时演练":b.Record.PlayTitle;
            if (!drillReplay && b.State.playbookVersion==2) title+="   /   "+FiveZoneBook.BranchName(b.State.play,b.State.branch);
            panel.Text(R(267,82,480,27),title,19,Card);
            panel.Text(R(753,82,173,27),b.IsFrameStudy?"暂停布防":b.IsBranch?"假设推演":game.Page==0?"教学演练":"回放 "+(game.SelectedReplayIndex+1),17,Accent);
            DrawCourt(!drillReplay);
            DrawIntent(drillReplay);
            DrawTimeline();
        }

        void DrawSettings()
        {
            Label(18,87,218,31,"进攻战术",21);
            for (int i=0;i<3;i++) Button(18,126+44*i,216,39,FiveZoneBook.PlayName((FivePlay)i),Command.Play,i,(int)game.Play==i);
            Label(18,264,218,32,"战术分支",21);
            for (int i=0;i<3;i++) Button(18,304+44*i,216,39,FiveZoneBook.BranchName(game.Play,i),Command.Branch,i,game.Branch==i);
            Label(18,454,218,32,"我的角色",21);
            string role=FiveRules.Number(game.Role)+" "+FiveRules.Roles[game.Role]+(FiveCoach.Recommended(game.Play)==game.Role?" · 推荐":"");
            Button(18,504,216,40,role,Command.Roles,active:roles);
            if (roles) for (int i=0;i<5;i++)
                Button(18,549+39*i,216,36,FiveRules.Number(i)+" "+FiveRules.Roles[i],Command.Role,i,game.Role==i);
        }

        void DrawHistory()
        {
            Label(18,87,226,31,"练习记录 · "+game.History.Count,21);
            for (int row=0;row<HistoryPageSize;row++)
            {
                int i=historyOffset+row;
                if (i>=game.History.Count) break;
                var r=game.History[i];
                float y=131+row*97;
                var bounds=R(18,y,216,87);
                bool active=r.id==game.SelectedReplayId;
                panel.Box(bounds,active?Green:overPanel&&bounds.Contains(cursor)?Border:Card);
                Hit(bounds,Command.History,i);
                var color=active?Card:Ink;
                panel.Text(R(26,y+5,202,24),r.IsDrill?"即时演练":r.PlayTitle,18,color);
                panel.Text(R(26,y+32,204,24),"我控 "+FiveRules.Number(r.frames[0].controlled)+" · "+(r.IsDrill?FiveRules.Roles[r.frames[0].controlled]:r.CooperationOutcome),15,color);
                var date=r.CreatedAt(DateTime.Now);
                panel.Text(R(26,y+58,204,24),(date?.ToString("MM/dd HH:mm")??"日期未知")+" · "+(r.End-r.Start).ToString("F1")+" 秒",15,color);
            }
            Button(18,628,103,40,"上一组",Command.EarlierHistory,enabled:historyOffset>0);
            Button(130,628,104,40,"下一组",Command.LaterHistory,enabled:historyOffset+HistoryPageSize<game.History.Count);
            if (game.SkippedFiles>0) Note(18,683,216,80,"已跳过 "+game.SkippedFiles+" 份无法读取的文件。");
        }

        static string AdaptHint(string hint)
        {
            if (string.IsNullOrEmpty(hint)) return "";
            return hint.Replace("按 Q","按 RT").Replace("按 C","暂停后").Replace("C 再 call 战术","重新组织战术")
                .Replace("C 可重新组织","可在暂停后重新组织").Replace("C 重新组织","重新组织").Replace("V 看回放","结束本轮看回放")
                .Replace("V 复盘","结束本轮看回放").Replace("按 E","调整站位");
        }

        void DrawIntent(bool drillReplay)
        {
            var b=game.Board; var s=b.State;
            Box(950,78,232,422,Card);
            if (drillReplay)
            {
                Label(962,94,210,48,"本轮回顾",22);
                Note(962,157,208,47,"我控 "+FiveRules.Number(s.controlled)+" "+FiveRules.Roles[s.controlled],18);
                Label(962,225,208,34,"回合结果",18);
                Label(962,261,208,218,b.TimelineRecord.DrillSummary);
            }
            else if (!string.IsNullOrEmpty(b.LessonEnding))
            {
                Label(962,94,209,88,b.LessonEnding,22);
                Label(962,201,209,248,AdaptHint(b.LessonEndingDetail));
            }
            else
            {
                Note(962,93,209,25,s.playbookVersion==2?"阶段 "+(s.phase+1)+" / "+FiveZoneBook.Count(s.play,s.branch):"当前阶段");
                Label(962,124,209,60,s.phaseName,20);
                Note(962,194,209,25,"进攻目标");
                Label(962,224,209,100,AdaptHint(s.playbookVersion==2?FiveZoneBook.Frame(s.play,s.branch,s.phase).cue:s.attackIntent));
                Note(962,339,209,24,"防守反应");
                Label(962,369,209,124,AdaptHint(s.defenseIntent));
            }
            int hover=overPanel?FiveCourtView.Pick(Court,s,cursor,b):-1;
            int detail=hover>=0?hover:selected;
            if (detail>=0)
            {
                Label(956,516,226,30,FiveRules.Number(detail)+" "+(s.pinned[detail]?"· 已固定":""),20);
                Note(956,553,226,93,AdaptHint(s.tasks[detail]),17);
            }
            else Note(956,520,226,108,drillReplay?"拖动时间轴回看球权变化。暂停后可拖动球员观察补防。":"指向球员查看职责。暂停后，按住 RT 拖动球员观察补防。",17);
            if (selected>=0 && s.pinned[selected]) Button(953,648,226,39,"解除固定 "+FiveRules.Number(selected),Command.Pin,enabled:!b.Playing);
            string start=drillReplay?"下一轮即时演练":game.Page==1&&s.playbookVersion==0?"选择新版战术练习":"以 "+FiveRules.Number(game.Role)+" 开始练习";
            Button(953,706,229,48,start,drillReplay?Command.StartDrill:Command.StartPractice,active:true);
        }

        void DrawTimeline()
        {
            var b=game.Board;
            var markers=FiveCourtUI.TimelineMarkers(b.TimelineRecord);
            string tip=null;
            for (int i=0;i<markers.Length;i++)
            {
                float x=Mathf.Lerp(Track.xMin,Track.xMax,Mathf.InverseLerp(b.Start,b.End,markers[i].time));
                var hit=R(x-10,639,20,34);
                bool hot=overPanel && hit.Contains(cursor);
                panel.Disc(new Vector2(x,655),hot?8:5,Green);
                Hit(hit,Command.Marker,i);
                if (hot) tip=AdaptHint(markers[i].label);
            }
            if (tip!=null) panel.Text(R(265,602,650,27),tip,15,Card,true);
            Box(Track.x,686,Track.width,6,Border);
            float current=Track.width*Mathf.InverseLerp(b.Start,b.End,b.Time);
            Box(Track.x,686,current,6,Green);
            panel.Disc(new Vector2(Track.x+current,Track.y),10,Green);
            Hit(R(Track.x-12,674,Track.width+24,30),Command.Slider);
            Note(847,672,94,35,b.Time.ToString("F1")+"/"+b.End.ToString("F1"),14);
            Button(253,710,112,40,"上一节点",Command.Previous);
            Button(373,710,138,40,b.Playing?"暂停":b.IsBranch?"恢复并播放":"播放",Command.TogglePlay,active:true);
            Button(518,710,112,40,"下一节点",Command.Next);
            Button(637,710,74,40,b.Speed.ToString("0.##")+"×",Command.Speed);
            Button(718,710,101,40,"更多",Command.More,active:more);
            if (b.CanUndo) Button(826,710,109,40,"撤销",Command.Undo);
            if (more)
            {
                Button(253,757,100,37,"回到起点",Command.Start);
                Button(360,757,83,37,"单步",Command.Step);
                if (selected>=0)
                {
                    Button(450,757,119,37,b.State.pinned[selected]?"解除固定":"固定站位",Command.Pin,enabled:!b.Playing);
                    if (selected<5)
                    {
                        Button(575,757,126,37,"设为持球者",Command.Holder,enabled:!b.Playing);
                        if (b.State.playbookVersion!=2)
                            Button(707,757,108,37,"传给 "+FiveRules.Number(selected),Command.Pass,enabled:!b.Playing&&!b.IsFrameStudy&&b.State.holder>=0&&b.State.holder<5&&b.State.holder!=selected&&b.State.flight==null&&!b.State.turnover);
                    }
                }
            }
            if (b.IsBranch) Button(820,757,115,37,"恢复原站位",Command.Restore);
        }

        static Color Faded(Color c,float alpha) { c.a=alpha; return c; }
        static Vector2 OnCourt(Vector2 p) => FiveCourtView.ScreenPoint(Court,p);
        void Dashes(Vector2 a,Vector2 b,float width,float gap,Color color)
        {
            var delta=b-a;
            float length=delta.magnitude;
            if (length<.01f) return;
            var dir=delta/length;
            for (float d=0;d<length;d+=gap)
                panel.Line(a+dir*d,a+dir*Mathf.Min(length,d+gap*.45f),width,color);
        }

        void DrawTrails(FiveBoard board,int focus)
        {
            if (board.IsFrameStudy) return;
            var record=board.Record;
            float until=board.Time, from=until-2.5f;
            var frames=record.frames;
            int lo=0, hi=frames.Count;
            while (lo<hi)
            {
                int mid=(lo+hi)/2;
                if (frames[mid].time<=from) lo=mid+1; else hi=mid;
            }
            for (int j=Mathf.Max(1,lo);j<=frames.Count;j++)
            {
                var a=frames[j-1];
                if (a.time>=until) break;
                var b=j<frames.Count?frames[j]:board.State;
                float dt=b.time-a.time;
                if (dt<=0) continue;
                float start=Mathf.Clamp01((from-a.time)/dt), end=Mathf.Clamp01((until-a.time)/dt);
                float age=Mathf.Clamp01((Mathf.Min(until,b.time)-from)/2.5f);
                for (int id=0;id<10;id++)
                {
                    var p=a.positions[id]; var q=b.positions[id];
                    if ((q-p).sqrMagnitude<.00002f || Vector2.Distance(p,q)>8*dt+.15f) continue;
                    var color=id<5?FiveCourtView.Offense:FiveCourtView.Defense;
                    float opacity=focus>=0&&id!=focus?.17f:.8f;
                    panel.Line(OnCourt(Vector2.Lerp(p,q,start)),OnCourt(Vector2.Lerp(p,q,end)),
                        1+2.8f*age,Faded(color,age*age*opacity));
                }
            }
        }

        void DrawCourt(bool overlays)
        {
            var b=game.Board; var s=b.State;
            panel.Court(Court);
            Hit(Court,Command.Court);
            float radius=FiveCourtView.Radius(Court), now=Time.realtimeSinceStartup;
            int hover=overPanel?FiveCourtView.Pick(Court,s,cursor,b):-1;
            Vector2 Position(int i) => OnCourt(b.DisplayPosition(i,now));
            DrawTrails(b,hover>=0?hover:selected);
            if (overlays)
            {
                void Link(int left,int right)
                {
                    var p=Position(left); var q=Position(right); var direction=(q-p).normalized;
                    if (Vector2.Distance(p,q)>2*radius)
                        Dashes(p+direction*radius,q-direction*radius,1.5f,9,Faded(FiveCourtView.Defense,.53f));
                }
                int middle=s.playbookVersion==2?9:8;
                Link(5,6); Link(7,middle); Link(middle,middle==9?8:9);
                if (FiveCourtView.ShowBallScreenMark(s))
                {
                    var d=Vector2.down;
                    if (s.playbookVersion==2)
                    {
                        int screened=FiveCoach.ActiveScreened(s);
                        if (screened>=0 && screened<5 && s.screener>=0 && s.screener<5)
                        {
                            var toward=Position(screened+5)-Position(s.screener);
                            if (toward.sqrMagnitude>.01f) d=toward.normalized;
                        }
                    }
                    var center=OnCourt(s.screenPoint); var tip=center+d*radius*1.65f;
                    var cross=new Vector2(-d.y,d.x)*radius*.82f;
                    float width=Mathf.Max(2,radius*.18f);
                    var outline=new Color(.055f,.09f,.085f);
                    panel.Line(center,tip,width+2.5f,outline);
                    panel.Line(tip-cross,tip+cross,width+2.5f,outline);
                    panel.Line(center,tip,width,Color.white);
                    panel.Line(tip-cross,tip+cross,width,Color.white);
                }
                if (s.flight!=null) Dashes(OnCourt(s.flight.origin),OnCourt(s.flight.destination),
                    s.flight.shot?2.3f:1.7f,9,Faded(FiveCourtView.MapBall,.72f));
            }
            void Actor(int id)
            {
                var p=Position(id); bool mine=id==s.controlled;
                float shift=b.DefenderShiftOpacity(id,now);
                if (mine || id==hover || id==selected || shift>0)
                {
                    Color ring=mine?Accent:id==hover||id==selected?Card:Faded(FiveCourtView.MapOffense,shift);
                    panel.Disc(p,radius+4.5f,ring);
                    panel.Disc(p,radius+2,Floor);
                }
                bool offense=id<5;
                panel.Disc(p,radius+1,offense?Ink:FiveCourtView.Defense);
                panel.Disc(p,radius,offense?(mine?Accent:FiveCourtView.Offense):Ink);
                panel.Text(R(p.x-radius,p.y-radius,2*radius,2*radius),FiveRules.Number(id),16,
                    offense?Ink:FiveCourtView.Defense,true);
                if (s.pinned[id]) panel.Disc(p+Vector2.one*radius*.72f,4,Accent);
            }
            for (int i=0;i<10;i++) if (i!=s.controlled) Actor(i);
            Actor(s.controlled);
            bool heldBall=s.flight==null && s.holder>=0 && s.holder<10;
            Vector2 ball=heldBall?Position(s.holder)+new Vector2(radius,-radius*.72f):OnCourt(s.Ball);
            float br=heldBall?6.4f:8;
            panel.Disc(ball,br+1.4f,Card); panel.Disc(ball,br,FiveCourtView.MapBall);
            panel.Line(ball+new Vector2(-br,-2),ball+new Vector2(br,2),1.1f,Ink);
            panel.Line(ball+new Vector2(2,-br),ball+new Vector2(-2,br),1.1f,Ink);
            if (heldBall)
            {
                var holder=Position(s.holder);
                float y=holder.y-radius-26;
                if (y<Court.yMin) y=holder.y+radius+3;
                var tag=R(holder.x-22,y,44,19);
                panel.Box(tag,Ink); panel.Text(tag,"持球",14,Accent,true);
            }
        }
    }
}
#endif
