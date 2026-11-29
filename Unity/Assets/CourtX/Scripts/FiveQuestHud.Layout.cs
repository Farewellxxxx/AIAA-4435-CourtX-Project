#if COURTX_QUEST || UNITY_EDITOR
using System;
using UnityEngine;

namespace CourtX
{
    public sealed partial class FiveQuestHud
    {
        [Serializable]
        struct Offsets
        {
            public Vector2 map, role, status;
        }
        enum Item { None, Map, Role, Status, Restore, Done }

        const string PositionsKey="CourtX.Quest.ClassicPositions";
        static readonly Vector2 MapHome=new Vector2(-.43f,.27f);
        static readonly Rect RestoreButton=BoxAt(new Vector2(.13f,-.60f),.20f,.072f);
        static readonly Rect DoneButton=BoxAt(new Vector2(.36f,-.60f),.19f,.072f);
        static readonly Color HoverInk=new Color(.50f,.98f,.79f);
        readonly Rect[] frames=new Rect[(int)Item.Status+1];
        Offsets offsets;
        Item hover,pressed;
        Vector2 grabPoint,originalOffset;
        public bool EditingLayout {get;private set;}

        static Rect BoxAt(Vector2 center,float width,float height) =>
            new Rect(center-new Vector2(width,height)*.5f,new Vector2(width,height));

        void LoadPositions()
        {
            string saved=PlayerPrefs.GetString(PositionsKey,"");
            if(string.IsNullOrEmpty(saved))return;
            try { offsets=JsonUtility.FromJson<Offsets>(saved); }
            catch(ArgumentException) { offsets=default; }
            SetOffset(Item.Map,offsets.map);
            SetOffset(Item.Role,offsets.role);
            SetOffset(Item.Status,offsets.status);
        }

        Vector2 Offset(Item item) => item==Item.Map?offsets.map:item==Item.Role?offsets.role:offsets.status;

        void SetOffset(Item item,Vector2 delta)
        {
            // Allow the longest in-game message, and keep the toolbar below the draggable area.
            Rect home=item==Item.Map?BoxAt(MapHome,.334f,.313f):
                item==Item.Role?BoxAt(RoleCenter,.43f,.073f):new Rect(-.43f,CueCenter.y-.043f,.86f,.168f);
            if(float.IsNaN(delta.x)||float.IsNaN(delta.y)||float.IsInfinity(delta.x)||float.IsInfinity(delta.y))
                delta=Vector2.zero;
            delta.x=Mathf.Clamp(delta.x,-.88f-home.xMin,.88f-home.xMax);
            delta.y=Mathf.Clamp(delta.y,-.50f-home.yMin,.61f-home.yMax);
            if(item==Item.Map)offsets.map=delta;
            else if(item==Item.Role)offsets.role=delta;
            else offsets.status=delta;
        }

        public void BeginLayoutEdit()
        {
            if(gripLayout||!game.HasPausedPractice)return;
            EditingLayout=true;
            pressed=hover=Item.None;
        }

        public bool ProjectLayoutRay(Ray ray,out Vector2 point,out float distance)
        {
            point=default;distance=0;
            if(!EditingLayout||Vector3.Dot(ray.direction,root.forward)<.02f)return false;
            var plane=new Plane(root.forward,root.position);
            if(!plane.Raycast(ray,out distance)||distance>6)return false;
            point=root.InverseTransformPoint(ray.GetPoint(distance));
            return true;
        }

        Item Hit(Vector2 point)
        {
            if(DoneButton.Contains(point))return Item.Done;
            if(RestoreButton.Contains(point))return Item.Restore;
            // Later panels are drawn over earlier ones.
            for(int i=(int)Item.Status;i>0;i--)
                if(frames[i].Contains(point))return (Item)i;
            return Item.None;
        }

        static bool IsPanel(Item item) => item==Item.Map||item==Item.Role||item==Item.Status;

        public void CancelLayoutPress()
        {
            if(IsPanel(pressed))SetOffset(pressed,originalOffset);
            pressed=hover=Item.None;
        }

        void FinishLayoutEdit()
        {
            CancelLayoutPress();
            if(offsets.map==Vector2.zero&&offsets.role==Vector2.zero&&offsets.status==Vector2.zero)
                PlayerPrefs.DeleteKey(PositionsKey);
            else PlayerPrefs.SetString(PositionsKey,JsonUtility.ToJson(offsets));
            PlayerPrefs.Save();
            EditingLayout=false;
        }

        public void EditLayout(Ray ray,bool tracked,bool down,bool held,bool back)
        {
            if(!tracked){CancelLayoutPress();return;}
            if(back){FinishLayoutEdit();return;}
            bool hitPlane=ProjectLayoutRay(ray,out var point,out _);
            hover=hitPlane?Hit(point):Item.None;
            if(down)
            {
                pressed=hover;
                if(IsPanel(pressed)) { grabPoint=point;originalOffset=Offset(pressed); }
            }
            if(IsPanel(pressed)&&hitPlane)SetOffset(pressed,originalOffset+point-grabPoint);
            if(held)return;
            var clicked=pressed;
            pressed=Item.None;
            if(clicked!=hover)return;
            if(clicked==Item.Restore)offsets=default;
            if(clicked==Item.Done)FinishLayoutEdit();
        }

        void Outline(Rect r,float width,Color color)
        {
            var a=r.min;var b=new Vector2(r.xMin,r.yMax);
            var c=r.max;var d=new Vector2(r.xMax,r.yMin);
            Line(a,b,width,color);Line(b,c,width,color);Line(c,d,width,color);Line(d,a,width,color);
        }

        void EditButton(Rect r,Item item,string caption)
        {
            bool hot=hover==item;
            Rect(r.center,r.width,r.height,hot?new Color(.12f,.32f,.25f):Panel);
            Outline(r,hot?.004f:.002f,hot?HoverInk:Mark);
            Label(r.center,24,caption,Color.white);
        }

        void DrawEditor()
        {
            for(int i=1;i<frames.Length;i++)
            {
                var item=(Item)i;
                bool hot=pressed==item||pressed==Item.None&&hover==item;
                Outline(frames[i],hot?.006f:.002f,hot?HoverInk:Mark);
            }
            var captionCenter=new Vector2(-.25f,-.60f);
            Rect(captionCenter,.50f,.072f,Panel);
            Label(captionCenter,22,"按住 RT 拖动，松开放下",Color.white);
            EditButton(RestoreButton,Item.Restore,"恢复默认");
            EditButton(DoneButton,Item.Done,"完成");
        }
    }
}
#endif
