using UnityEngine;

namespace CourtX
{
    // A phase is one authored CourtLab frame. The current frame owns the ball
    // until a pass to the next frame's holder has physically arrived.
    public static class FiveCoach
    {
        public const float Arrival = .48f;
        public const float PlayerArrival = 1f;
        const float ReadSeconds = 1.15f;
        const float SettledSeconds = .72f;

        static FiveZoneFrame Current(FiveState s) => FiveZoneBook.Frame(s.play,s.branch,s.phase);
        public static int Recommended(FivePlay play) => FiveZoneBook.Recommended(play);
        public static bool AtFinish(FiveState s) => s.phase >= FiveZoneBook.Count(s.play,s.branch)-1;

        public static FiveState Create(FivePlay play,int role,int branch=0)
        {
            var s=FiveRules.Create(play,FiveDefense.Balanced,role,0);
            s.guided=true;
            s.playbookVersion=2;
            s.branch=Mathf.Clamp(branch,0,2);
            var first=Current(s);
            s.holder=first.holder;
            for(int i=0;i<5;i++)
            {
                s.positions[i]=first.offense[i];
                s.positions[i+5]=first.defense[i];
            }
            FiveRules.Event(s,first.title);
            FiveRules.Refresh(s);
            return s;
        }

        public static int Receiver(FiveState s)
        {
            if(AtFinish(s))return -1;
            int next=FiveZoneBook.Frame(s.play,s.branch,s.phase+1).holder;
            return next==Current(s).holder?-1:next;
        }

        static FiveZoneArrow Route(FiveZoneFrame frame)
        {
            foreach(var arrow in frame.arrows)
                if(arrow.player>=0&&arrow.via!=null&&arrow.via.Length>0)return arrow;
            return null;
        }

        static bool ShooterCut(FiveState s) => IsGuidedPlayer(s,0)&&s.play==FivePlay.Horns&&
            (s.phase>0||s.flight?.from==0&&s.flight.to==1||s.pendingGuidedCatch&&s.holder==1);

        static Vector2 GuardSpot(FiveState s,int phase) => FiveZoneBook.Frame(s.play,s.branch,phase).offense[0];

        static bool HoldingPick(FiveState s) => !s.demo&&!s.pickReleased&&s.play==FivePlay.Screen&&
            (s.phase==2||s.drill!=null&&s.phase==s.drill.decisionPhase&&s.drill.stage==FiveDrillStage.Prefix);

        internal static bool Planted(FiveState s,int id) => id==4&&s.guided&&s.playbookVersion>=2&&!s.demo&&
            s.play==FivePlay.Screen&&(s.phase==1||HoldingPick(s))&&s.screenActive;

        static float ScreenTolerance(FiveState s,int id)
        {
            if(IsGuidedPlayer(s,id))return PlayerArrival;
            return !s.demo&&s.play==FivePlay.Screen?.20f:Arrival;
        }

        internal static void TrackLandmarks(FiveState s)
        {
            if(ShooterCut(s)&&s.shooterLandmarks<2&&
                Vector2.Distance(s.positions[0],GuardSpot(s,2+s.shooterLandmarks))<=PlayerArrival)
                s.shooterLandmarks++;
            if(!HoldingPick(s)||!s.screenActive||s.holder!=0)return;
            var pick=s.positions[4];
            var guard=s.positions[0];
            // Crossing on the exit side releases the pick. A wide drive that already reached
            // the opening also counts; no particular shoulder coordinate has to be stepped on.
            var beyond=guard-pick;
            if(beyond.y<-.35f&&(beyond.x>.35f||Vector2.Distance(guard,GuardSpot(s,2))<=PlayerArrival))
            {
                s.pickReleased=true;
                if(s.controlled==4)s.playerSpotReached=false;
            }
        }

        internal static void HoldPick(FiveState s)
        {
            if(!HoldingPick(s))return;
            var frame=FiveZoneBook.Frame(s.play,s.branch,1);
            s.targets[4]=frame.offense[4];
            s.targets[6]=Vector2.MoveTowards(frame.defense[1],s.positions[0],.32f);
            s.screener=4;s.screenPoint=s.positions[4];
            s.screenActive=Vector2.Distance(s.screenPoint,s.targets[4])<=ScreenTolerance(s,4);
        }

        public static Vector2 AssistedTarget(FiveState s)
        {
            if(HoldingPick(s)&&s.controlled==0)
            {
                var pick=FiveZoneBook.Frame(s.play,s.branch,1).offense[4];
                if(s.positions[0].y>pick.y+.12f)return pick+new Vector2(1.05f,0);
            }
            return RunTarget(s);
        }

        static Vector2 Destination(FiveState s,FiveZoneFrame frame,int id)
        {
            if(IsGuidedPlayer(s,id))
            {
                if(id==4&&frame.id=="hp-entry")return FiveZoneBook.Frame(s.play,s.branch,2).offense[4];
                if(id==0&&ShooterCut(s))return GuardSpot(s,s.shooterLandmarks==0?2:3);
                if(id==0&&s.play==FivePlay.Screen&&(s.phase==1||s.phase==2))return GuardSpot(s,2);
            }
            if(id==4&&HoldingPick(s))return FiveZoneBook.Frame(s.play,s.branch,1).offense[4];
            var route=Route(frame);
            if(route!=null&&s.routePoint<route.via.Length)
            {
                if(id==route.player)return route.via[s.routePoint];
                // Keep the ball screen set until the dribbler clears 05's shoulder.
                if(frame.id=="gd-gap"&&id==4&&s.demo)
                    return FiveZoneBook.Frame(s.play,s.branch,s.phase-1).offense[id];
            }
            return frame.offense[id];
        }

        static bool IsGuidedPlayer(FiveState s,int id) => !s.demo&&s.drill==null&&id==s.controlled;

        public static Vector2 RunTarget(FiveState s) => s.drill!=null
            ? FiveDrill.EntrySpot(s) : Destination(s,Current(s),s.controlled);

        public static bool NeedsRunTarget(FiveState s)
        {
            if(s==null||!s.guided||s.playbookVersion<2||s.demo||s.success||s.turnover||s.flight?.shot==true)return false;
            if(s.drill!=null)return FiveDrill.AwaitingPlayer(s)&&
                Vector2.Distance(s.positions[s.controlled],RunTarget(s))>PlayerArrival;
            if(ShooterCut(s))return s.shooterLandmarks<2;
            if(s.play==FivePlay.Screen&&s.controlled==0&&s.phase==1)return false;
            return !InPlace(s,s.controlled);
        }

        public static bool InPlace(FiveState s,int id)
        {
            bool player=IsGuidedPlayer(s,id);
            if(player&&id==0)
            {
                if(ShooterCut(s))return s.phase<2||s.shooterLandmarks>=(s.phase==2?1:2);
                if(s.play==FivePlay.Screen&&s.phase==1)return true;
            }
            return player&&s.playerSpotReached||
                Vector2.Distance(s.positions[id],Destination(s,Current(s),id))<=(player?PlayerArrival:Arrival);
        }

        static bool Set(FiveState s,FiveZoneFrame frame)
        {
            var route=Route(frame);
            if(route!=null&&s.routePoint<route.via.Length&&!IsGuidedPlayer(s,route.player))return false;
            if(s.play==FivePlay.Screen&&!s.demo&&s.phase==1&&!s.screenActive)return false;
            if(HoldingPick(s)&&s.drill==null)return false;
            for(int i=0;i<5;i++)
            {
                if(s.drill!=null)
                {
                    var set=HoldingPick(s)?FiveZoneBook.Frame(s.play,s.branch,1):frame;
                    if(i!=s.controlled&&!FiveDrill.AtMark(s,i,i==4?set.offense[i]:frame.offense[i],Arrival)||
                        !FiveDrill.AtMark(s,5+i,i==1?set.defense[i]:frame.defense[i],.72f))return false;
                }
                else if(!InPlace(s,i)||Vector2.Distance(s.positions[5+i],frame.defense[i])>.72f)return false;
            }
            return true;
        }

        public static bool Ready(FiveState s) =>
            !s.success&&!s.turnover&&s.flight==null&&s.phaseAge>=ReadSeconds&&s.settledAge>=SettledSeconds&&Set(s,Current(s));

        public static bool CanPass(FiveState s,int to) =>
            to>=0&&s.holder==Current(s).holder&&to==Receiver(s)&&Ready(s);

        public static string Cue(FiveState s,int id)
        {
            var frame=Current(s);
            if(s.turnover||s.madeBasket)return s.lastEvent;
            if(s.flight?.shot==true)return FiveRules.Number(s.flight.from)+" 已出手，观察投篮。";
            if(id==s.controlled&&s.time<s.teachingCatchCueUntil)return s.teachingCatchCue;
            if(s.flight!=null&&s.flight.to==id)return "保持接球位置，准备接 "+FiveRules.Number(s.flight.from)+" 的传球。";
            if(s.pendingGuidedCatch&&s.holder==id)return InPlace(s,id)?"已提前接球，保持球权，等队友完成这次落位。":"已提前接球，带球到高亮圈完成落位。";
            if(s.holder==id&&s.holder!=frame.holder)return "瞄准 "+FiveRules.Number(frame.holder)+" 按 Q 回传，重新衔接当前配合。";
            if(id==0&&ShooterCut(s)&&s.shooterLandmarks<2)
                return s.shooterLandmarks==0?"切到篮下。":"跑到右底角。";
            if(!InPlace(s,id))return (s.holder==id?"带球到高亮圈。":"跑到高亮圈。")+frame.tasks[id];
            if(s.holder==id)
            {
                if(!Ready(s))return "保持球权，等队友落位并观察防守。"+frame.tasks[id];
                if(AtFinish(s))return "站稳，瞄准篮筐，按 Q 投篮。";
                int to=Receiver(s);
                if(to>=0)return "瞄准 "+FiveRules.Number(to)+"，按 Q 传球。"+frame.tasks[id];
            }
            return frame.tasks[id];
        }

        public static void Describe(FiveState s)
        {
            var frame=Current(s);
            bool stopped=s.success||s.turnover||s.flight?.shot==true;
            s.phaseName=s.madeBasket?"投篮命中":s.flight?.shot==true?"投篮出手":frame.title;
            s.attackIntent=frame.offenseIntent;
            s.defenseIntent=frame.defenseIntent;
            var screen=Screen(s,frame);
            s.screener=screen.screener;
            s.screenActive=!stopped&&s.screener>=0&&
                Vector2.Distance(s.positions[s.screener],screen.offense[s.screener])<=
                    ScreenTolerance(s,s.screener);
            if(s.screener>=0)s.screenPoint=s.positions[s.screener];
            for(int i=0;i<5;i++)
            {
                s.targets[i]=stopped?s.positions[i]:Destination(s,frame,i);
                s.targets[5+i]=stopped?s.positions[5+i]:frame.defense[i];
                s.tasks[i]=Cue(s,i);
                s.tasks[5+i]=frame.tasks[5+i];
            }
            if(!stopped)HoldPick(s);
        }

        public static int ActiveScreened(FiveState s) =>
            s.screenActive&&s.guided&&s.playbookVersion>=2?Screen(s,Current(s)).screened:-1;

        static FiveZoneFrame Screen(FiveState s,FiveZoneFrame frame)
        {
            if(HoldingPick(s))return FiveZoneBook.Frame(s.play,s.branch,1);
            if(s.demo&&frame.id=="gd-gap"&&s.routePoint==0)
                return FiveZoneBook.Frame(s.play,s.branch,s.phase-1);
            return frame;
        }

        public static Vector2 RouteDefender(FiveState s,int actor,Vector2 from,Vector2 next)
        {
            if(!s.guided||s.playbookVersion<2||actor<5)return next;
            // X2 still has to get around O5's body as O5 begins to roll.
            bool trailing=!s.demo&&s.play==FivePlay.Screen&&actor==6&&s.phase==2&&s.pickReleased;
            if(!trailing&&(!s.screenActive||actor!=5+Screen(s,Current(s)).screened))return next;
            Vector2 obstacle=trailing?s.positions[4]:s.screenPoint;
            float gap=!s.demo&&s.play==FivePlay.Screen?.76f:.64f;
            if((next-obstacle).sqrMagnitude>=gap*gap)return next;
            var normal=(from-obstacle).normalized;
            if(normal.sqrMagnitude<.01f)normal=Vector2.left;
            var tangent=new Vector2(-normal.y,normal.x);
            if(Vector2.Dot(tangent,s.targets[actor]-from)<0)tangent=-tangent;
            return obstacle+(normal*gap+tangent*(next-from).magnitude).normalized*gap;
        }

        internal static void Next(FiveState s)
        {
            var last=Destination(s,Current(s),s.controlled);
            bool reached=s.playerSpotReached;
            s.phase++;
            s.teachingCatchCueUntil=0;
            s.phaseAge=0;
            s.settledAge=0;
            s.pendingGuidedCatch=false;
            s.routePoint=0;
            s.playerSpotReached=reached&&Vector2.Distance(last,Destination(s,Current(s),s.controlled))<=PlayerArrival;
            if(s.play==FivePlay.Screen&&s.controlled==0&&s.phase==2)s.playerSpotReached=false;
            FiveRules.Event(s,s.drill==null?Current(s).title:"队友正在落位。");
        }

        public static void Catch(FiveState s,FiveFlight flight)
        {
            if(flight.from!=Current(s).holder)return;
            int receiver=Receiver(s);
            if(flight.to!=receiver)
            {
                if(IsGuidedPlayer(s,flight.from))
                {
                    string step=receiver>=0?"这一拍应由 "+FiveRules.Number(receiver)+" 接应。":
                        AtFinish(s)?"这一拍轮到你投篮。":"这一拍需要你持球完成落位。";
                    s.teachingCatchCue=FiveRules.Number(flight.to)+" 接到了球。"+step;
                    s.teachingCatchCueUntil=s.time+3.5f;
                }
                return;
            }
            if(flight.advancesBeat)Next(s);
            else s.pendingGuidedCatch=true;
        }

        internal static void SettleFrame(FiveState s,float dt)
        {
            var frame=Current(s);
            var route=Route(frame);
            if(IsGuidedPlayer(s,s.controlled)&&InPlace(s,s.controlled))s.playerSpotReached=true;
            if(route!=null&&!IsGuidedPlayer(s,route.player)&&s.routePoint<route.via.Length&&
                (s.drill!=null&&route.player==s.controlled||InPlace(s,route.player)))
            {
                var previous=Destination(s,frame,s.controlled);
                s.routePoint++;
                if(previous!=Destination(s,frame,s.controlled))s.playerSpotReached=false;
            }
            if(s.screenActive)s.usedScreen=true;
            s.settledAge=Set(s,frame)?s.settledAge+dt:0;
        }

        public static void Tick(FiveState s,int human,float dt)
        {
            if(s.success||s.turnover||s.holder<0||s.flight!=null)
            {
                // A guided player can complete an off-ball run while a pass travels.
                if(s.flight!=null&&!s.flight.shot&&IsGuidedPlayer(s,s.controlled)&&InPlace(s,s.controlled))
                    s.playerSpotReached=true;
                return;
            }
            var frame=Current(s);
            SettleFrame(s,dt);
            if(s.pendingGuidedCatch)
            {
                if(Ready(s))Next(s);
                return;
            }
            if(s.holder!=frame.holder)
            {
                if(s.holder!=human&&s.passCooldown<=0)FiveRules.Pass(s,frame.holder,true);
                return;
            }
            if(!Ready(s))return;
            if(AtFinish(s))
            {
                if(s.holder!=human&&s.passCooldown<=0)FiveRules.Shoot(s);
                return;
            }
            int receiver=Receiver(s);
            if(receiver<0)Next(s);
            else if(s.holder!=human&&s.passCooldown<=0)FiveRules.Pass(s,receiver);
        }
    }
}
