#if COURTX_QUEST || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourtX
{
    public sealed partial class FiveQuestBoard : IDisposable
    {
        enum Command
        {
            None, Tactics, Drill, Replay, Help, Back, PausedMenu, Resume, Call, Restart, Finish,
            StartPractice, StartDrill, ResultReplay, Play, Branch, Roles, Role, History,
            EarlierHistory, LaterHistory, Court, Slider, Marker, Previous, TogglePlay, Next, ToggleHud, EditLayout,
            Speed, More, Undo, Restore, Start, Step, Pin, Holder, Pass, Retry
        }
        struct Zone
        {
            public Rect bounds;
            public Command command;
            public int index;
            public bool Matches(Zone other) => command==other.command && index==other.index;
        }
        static readonly Rect Court = new Rect(322,113,540,504);
        static readonly Rect Track = new Rect(300,689,546,0);
        const int HistoryPageSize=5;
        readonly FiveCourtGame game;
        readonly Camera eye;
        readonly FiveQuestPanel panel;
        public bool GripLayout { get; private set; }
        public event Action<bool> HudModeChanged;
        public event Action LayoutEditRequested;
        readonly List<Zone> zones = new List<Zone>(48);
        Zone pressed;
        Vector2 cursor, dragOrigin, previousDrag;
        bool visible, held, help, menu, roles, more, dragged;
        int selected=-1, dragActor=-1, historyOffset;
        float nextRefresh, nextScroll;
        bool overPanel;

        public FiveQuestBoard(FiveCourtGame game, Camera eye, bool gripLayout=false)
        {
            this.game=game;
            this.eye=eye;
            GripLayout=gripLayout;
            panel=new FiveQuestPanel();
            panel.Root.localScale*=1.17f;
        }

        public Vector3 WorldPoint(Vector2 pixels) => panel.Root.TransformPoint(new Vector3(
            pixels.x-FiveQuestPanel.Width*.5f,FiveQuestPanel.Height*.5f-pixels.y,0));

        bool Project(Ray ray, out Vector2 point, out float distance)
        {
            distance=0; point=default;
            if (!visible) return false;
            var plane=new Plane(-panel.Root.forward,panel.Root.position);
            if (Vector3.Dot(ray.direction,panel.Root.forward)<=.001f || !plane.Raycast(ray,out distance)) return false;
            var local=panel.Root.InverseTransformPoint(ray.GetPoint(distance));
            point=new Vector2(local.x+FiveQuestPanel.Width*.5f,FiveQuestPanel.Height*.5f-local.y);
            return true;
        }

        static bool Inside(Vector2 p) => p.x>=0 && p.x<=FiveQuestPanel.Width && p.y>=0 && p.y<=FiveQuestPanel.Height;
        public bool TryRayDistance(Ray ray, out float distance) => Project(ray,out var p,out distance) && Inside(p);

        public void SetVisible(bool value)
        {
            if (visible==value) return;
            CancelPress();
            visible=value;
            panel.Root.gameObject.SetActive(value);
            if (!visible) return;
            var forward=Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized;
            if (forward.sqrMagnitude<.01f) forward=Vector3.forward;
            panel.Root.SetPositionAndRotation(eye.transform.position+forward*1.85f-Vector3.up*.10f,Quaternion.LookRotation(forward));
            held=false; overPanel=false; menu=game.HasPausedPractice; help=false;
            ResetSelection();
            RevealSelectedReplay();
            Draw();
        }

        void RevealSelectedReplay()
        {
            historyOffset=Mathf.Max(0,game.SelectedReplayIndex)/HistoryPageSize*HistoryPageSize;
        }

        void ResetSelection() { selected=-1; roles=false; more=false; }

        void CancelPress()
        {
            if (dragActor>=0) game.Board.EndEdit();
            dragActor=-1; dragged=false; pressed=default;
        }

        void Seek(Vector2 p)
        {
            var b=game.Board;
            float t=Mathf.Lerp(b.Start,b.End,Mathf.InverseLerp(Track.xMin,Track.xMax,p.x));
            if (b.Playing || Mathf.Abs(t-b.Time)>.001f) b.Seek(t);
        }

        public void Tick(Ray ray, bool tracked, bool triggerHeld, Vector2 stick, bool backPressed)
        {
            if (!visible) return;
            bool projected=Project(ray,out var point,out _);
            overPanel=tracked && projected && Inside(point);
            cursor=point;
            if (backPressed)
            {
                CancelPress();
                if (help) help=false;
                else if (menu) game.ResumePractice();
                else if (game.HasPausedPractice) menu=true;
                else if (game.Page!=0) { game.ShowPage(0); ResetSelection(); }
                held=triggerHeld;
                Draw();
                return;
            }

            if (tracked && !triggerHeld && !help && !menu && game.Page==1 && Mathf.Abs(stick.y)>.65f)
            {
                if (Time.unscaledTime>=nextScroll)
                {
                    PageHistory(stick.y>0?-1:1);
                    nextScroll=Time.unscaledTime+.35f;
                    Draw();
                }
            }
            else nextScroll=0;

            Zone under=default;
            if (overPanel)
                for (int i=zones.Count-1;i>=0;i--)
                    if (zones[i].bounds.Contains(point)) { under=zones[i]; break; }
            bool refresh=Time.unscaledTime>=nextRefresh;
            if (!tracked) CancelPress();
            else if (triggerHeld && !held)
            {
                pressed=under;
                if (pressed.command==Command.Slider) Seek(point);
                if (pressed.command==Command.Court)
                {
                    selected=FiveCourtView.Pick(Court,game.Board.State,point,game.Board);
                    if (selected>=0 && !game.Board.Playing)
                    {
                        dragActor=selected; dragOrigin=previousDrag=point; game.Board.BeginEdit();
                    }
                }
                refresh=true;
            }
            else if (triggerHeld && projected)
            {
                if (pressed.command==Command.Slider) Seek(point);
                if (dragActor>=0 && (point-previousDrag).sqrMagnitude>=1)
                {
                    dragged |= (point-dragOrigin).sqrMagnitude>16;
                    if (dragged)
                    {
                        game.Board.PlaceFrame(dragActor,FiveCourtView.WorldPoint(Court,point));
                        game.Message=""; previousDrag=point;
                    }
                }
            }
            else if (!triggerHeld && held)
            {
                var released=pressed;
                CancelPress();
                if (released.Matches(under)) Execute(released.command,released.index);
                refresh=true;
            }
            held=triggerHeld;
            if (refresh) Draw();
        }

        void PageHistory(int direction)
        {
            int last=Mathf.Max(0,game.History.Count-1)/HistoryPageSize*HistoryPageSize;
            historyOffset=Mathf.Clamp(historyOffset+direction*HistoryPageSize,0,last);
        }

        void Execute(Command command, int index)
        {
            var b=game.Board;
            switch (command)
            {
                case Command.Tactics:
                    if (game.Page!=0) { game.ShowPage(0); ResetSelection(); }
                    menu=false;
                    break;
                case Command.Drill:
                    if (game.Page!=2) { game.OpenDrill(); ResetSelection(); }
                    menu=false;
                    break;
                case Command.Replay:
                    if (game.Page!=1) { game.ShowPage(1); RevealSelectedReplay(); ResetSelection(); }
                    menu=false;
                    break;
                case Command.ToggleHud:
                    GripLayout=!GripLayout;
                    HudModeChanged?.Invoke(GripLayout);
                    break;
                case Command.EditLayout: LayoutEditRequested?.Invoke(); break;
                case Command.Help: help=true; break;
                case Command.Back: help=false; break;
                case Command.PausedMenu: menu=true; break;
                case Command.Resume: game.ResumePractice(); break;
                case Command.Call: game.ResumePractice(); game.CallPlay(); break;
                case Command.Restart: game.StartPractice(); break;
                case Command.Finish: game.FinishPractice(); menu=false; RevealSelectedReplay(); ResetSelection(); break;
                case Command.StartPractice:
                    if (game.Page==1 && b.State.playbookVersion==0) game.SelectPlay(b.State.play);
                    else game.StartPractice();
                    ResetSelection();
                    break;
                case Command.StartDrill: game.StartDrill(); break;
                case Command.ResultReplay: game.SelectReplay(game.LiveRecord.id); RevealSelectedReplay(); ResetSelection(); break;
                case Command.Play: game.SelectPlay((FivePlay)index); ResetSelection(); break;
                case Command.Branch: if (game.Branch!=index) { game.SelectBranch(index); ResetSelection(); } break;
                case Command.Roles: roles=!roles; break;
                case Command.Role: game.Role=index; game.LoadLesson(); ResetSelection(); break;
                case Command.History: game.SelectReplay(index); ResetSelection(); break;
                case Command.EarlierHistory: PageHistory(-1); break;
                case Command.LaterHistory: PageHistory(1); break;
                case Command.Marker: b.Seek(FiveCourtUI.TimelineMarkers(b.TimelineRecord)[index].time); break;
                case Command.Previous: b.Jump(-1); break;
                case Command.TogglePlay: if (b.IsBranch && !b.Playing) b.Restore(); b.Playing=!b.Playing; break;
                case Command.Next: b.Jump(1); break;
                case Command.Speed: b.Speed=b.Speed<.75f?1:b.Speed<1.25f?1.5f:b.Speed<1.75f?2:.5f; break;
                case Command.More: more=!more; break;
                case Command.Undo: b.Undo(); break;
                case Command.Restore: b.Restore(); ResetSelection(); break;
                case Command.Start: b.Seek(b.Start); break;
                case Command.Step: b.StepOnce(); break;
                case Command.Pin: b.SetPinned(selected,!b.State.pinned[selected]); break;
                case Command.Holder: b.SetHolder(selected); break;
                case Command.Pass: if (b.Pass(selected)) b.Playing=true; break;
                case Command.Retry: game.RetrySave(); break;
            }
        }

        public void Dispose() { CancelPress(); panel.Dispose(); }
    }
}
#endif
