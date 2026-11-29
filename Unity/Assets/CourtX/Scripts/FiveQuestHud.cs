#if COURTX_QUEST || UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CourtX
{
    // One small binocular overlay. All court positions and labels come from the live round.
    public sealed partial class FiveQuestHud : System.IDisposable
    {
        readonly FiveCourtGame game;
        readonly Camera eye;
        readonly Transform root;
        readonly Mesh ink;
        readonly Material panels;
        readonly FiveQuestPanel letters;
        readonly List<Vector3> vertices=new List<Vector3>(700);
        readonly List<Color32> colors=new List<Color32>(700);
        readonly List<int> indices=new List<int>(1600);
        static readonly Color Panel=new Color(.035f,.085f,.075f,.86f);
        static readonly Color Mark=new Color(.65f,.78f,.70f,.85f);
        bool gripLayout;
        Vector2 mapCenter;
        float mapWidth, markerScale;
        readonly Transform arrow;
        readonly Material arrowInk;
        static readonly Vector2 RoleCenter=new Vector2(.33f,.37f);
        static readonly Vector2 PossessionCenter=new Vector2(0,-.23f);
        static readonly Vector2 CueCenter=new Vector2(0,-.33f);
        const float ClassicMapWidth=.32f;
        static readonly char[] Breaks={'。','，','；',' '};
        static readonly string[] Numbers = { "1", "2", "3", "4", "5" };
        const float TextUnitsPerMeter = 1000f;

        public FiveQuestHud(FiveCourtGame owner,Camera camera,bool gripLayout=false)
        {
            game=owner;eye=camera;
            LoadPositions();
            SetLayout(gripLayout);
            root=new GameObject("Quest practice HUD").transform;
            root.SetParent(camera.transform,false);
            root.localPosition=Vector3.forward*1.32f;
            var shader=Resources.Load<Shader>("FiveQuestPanel");
            panels=new Material(shader);
            panels.SetInt("_ZTest",(int)CompareFunction.Always);
            panels.renderQueue=3900;
            arrow=new GameObject("Quest waypoint arrow").transform;
            arrow.SetParent(camera.transform,false);
            arrow.localScale=Vector3.one*.105f;
            arrowInk=new Material(panels);
            arrowInk.SetTexture("_CourtTex",Resources.Load<Texture2D>("FiveRunArrow"));
            arrowInk.renderQueue=3902;
            arrow.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var arrowRenderer=arrow.gameObject.AddComponent<MeshRenderer>();
            arrowRenderer.sharedMaterial=arrowInk;
            arrowInk.EnableKeyword("COURTX_ARROW");
            arrowRenderer.shadowCastingMode=ShadowCastingMode.Off;
            arrowRenderer.receiveShadows=false;
            arrow.gameObject.SetActive(false);
            ink=new Mesh{name="Quest HUD map and panels"};ink.MarkDynamic();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=ink;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=panels;
            letters=new FiveQuestPanel("Quest HUD text",3901);
            letters.Root.SetParent(root,false);
            letters.Root.localPosition=new Vector3(0,0,-.003f);
            letters.Root.localScale=Vector3.one/TextUnitsPerMeter;
            letters.Root.gameObject.SetActive(true);
            root.gameObject.SetActive(false);
        }
        public void SetLayout(bool hold)
        {
            gripLayout=hold;
            mapCenter=hold?new Vector2(0,.018f):MapHome+offsets.map;
            mapWidth=hold?.54f:ClassicMapWidth;
            markerScale=mapWidth/ClassicMapWidth;
        }

        public void UpdateArrow(bool onCourt)
        {
            bool visible=false;
            if(onCourt&&game.ShowRunTarget)
            {
                var delta=FiveRules.World(FiveCoach.RunTarget(game.Live))-eye.transform.position;
                var right=Vector3.ProjectOnPlane(eye.transform.right,Vector3.up).normalized;
                float side=Vector3.Dot(delta,right);
                float ahead=Vector3.Dot(delta,Vector3.Cross(right,Vector3.up));
                float limit;
                if(eye.stereoEnabled)
                {
                    float Extent(Camera.StereoscopicEye which)
                    {
                        var p=eye.GetStereoProjectionMatrix(which);
                        return (1f+Mathf.Sign(side)*p.m02)/p.m00;
                    }
                    limit=Mathf.Max(Extent(Camera.StereoscopicEye.Left),Extent(Camera.StereoscopicEye.Right));
                }
                else limit=Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad)*eye.aspect;
                visible=ahead<0||Mathf.Abs(side)>ahead*limit;
                if(visible)
                {
                    var dir=new Vector2(side,Mathf.Min(0,ahead)).normalized;
                    arrow.localPosition=new Vector3(dir.x*.67f,dir.y*.51f,1.32f);
                    arrow.localRotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.down,dir));
                }
            }
            if(arrow.gameObject.activeSelf!=visible)arrow.gameObject.SetActive(visible);
        }

        void Label(Vector2 at, int size, string text, Color color)
        {
            var center = new Vector2(FiveQuestPanel.Width*.5f+at.x*TextUnitsPerMeter,
                FiveQuestPanel.Height*.5f-at.y*TextUnitsPerMeter);
            letters.CenteredLines(center,text,size,color);
        }
        public void Dispose()
        {
            letters.Dispose();
            if(root)Destroy(root.gameObject);
            if(arrow)Destroy(arrow.gameObject);
            Destroy(arrowInk);Destroy(ink);Destroy(panels);
        }
        static void Destroy(Object obj)
        {
            if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
        }
        Vector2 OnMap(Vector2 position)=>mapCenter+new Vector2(position.x,7-position.y)*(mapWidth/15f);
        void Face(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
        {
            int i=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            for(int n=0;n<4;n++)colors.Add(tint);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        void Rect(Vector2 center,float width,float height,Color color)
        {
            var u=Vector2.right*width/2;var v=Vector2.up*height/2;
            Face(center-u-v,center-u+v,center+u+v,center+u-v,color);
        }
        void Line(Vector2 a,Vector2 b,float width,Color color)
        {
            var p=Vector2.Perpendicular(b-a).normalized*width*.5f;
            Face(a-p,a+p,b+p,b-p,color);
        }
        void Dot(Vector2 at,float radius,Color color)
        {
            int start=vertices.Count;vertices.Add(at);colors.Add(color);
            const int count=14;
            for(int i=0;i<count;i++)
            {
                float angle=i*2*Mathf.PI/count;
                vertices.Add(at+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);colors.Add(color);
            }
            for(int i=0;i<count;i++){indices.Add(start);indices.Add(start+1+(i+1)%count);indices.Add(start+1+i);}
        }
        void MapLine(float x,float y,float x2,float y2)=>Line(OnMap(new Vector2(x,y)),OnMap(new Vector2(x2,y2)),.0017f*markerScale,Mark);
        void MapArc(Vector2 origin,float radius,float start,float stop)
        {
            var previous=Vector2.zero;
            for(int i=0;i<=32;i++)
            {
                float angle=Mathf.Lerp(start,stop,i/32f)*Mathf.Deg2Rad;
                var point=OnMap(origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);
                if(i>0)Line(previous,point,.0017f*markerScale,Mark);
                previous=point;
            }
        }
        void DrawMap(FiveState s)
        {
            if(!gripLayout)Rect(mapCenter,mapWidth+.014f,mapWidth/15f*14+.014f,Panel);
            MapLine(-7.5f,0,7.5f,0);MapLine(7.5f,0,7.5f,14);MapLine(7.5f,14,-7.5f,14);MapLine(-7.5f,14,-7.5f,0);
            MapLine(-2.45f,0,-2.45f,5.8f);MapLine(-2.45f,5.8f,2.45f,5.8f);MapLine(2.45f,5.8f,2.45f,0);
            MapLine(-6.6f,0,-6.6f,2.99f);MapLine(6.6f,0,6.6f,2.99f);
            MapArc(new Vector2(0,1.575f),6.75f,12.1f,167.9f);
            MapArc(new Vector2(0,5.8f),1.8f,0,360);
            Dot(OnMap(FiveFlight.Rim),.004f*markerScale,FiveCourtView.MapBall);
            var me=OnMap(s.positions[s.controlled]);
            var heading=game.ViewHeading;
            Line(me,me+new Vector2(heading.x,-heading.y)*(.030f*markerScale),.004f*markerScale,FiveCourtView.Accent);
            for(int i=0;i<10;i++)
            {
                var p=OnMap(s.positions[i]);
                if(i==s.controlled)Dot(p,.014f*markerScale,FiveCourtView.Accent);
                Dot(p,.0105f*markerScale,i<5?FiveCourtView.MapOffense:FiveCourtView.MapDefense);
                Label(p,Mathf.RoundToInt(14*markerScale),Numbers[i%5],new Color(.07f,.14f,.12f));
            }
            Dot(OnMap(s.Ball)+(s.flight==null?new Vector2(.009f,.008f)*markerScale:Vector2.zero),.0055f*markerScale,FiveCourtView.MapBall);
        }
        static string Wrap(string text,int columns,bool wrapAll=false)
        {
            if(text.Length<=columns)return text;
            int split=text.LastIndexOfAny(Breaks,columns-1,columns/2);
            int end=split<0?columns:split+1;
            if(!wrapAll)return text.Insert(end,"\n");
            return text.Substring(0,end)+"\n"+Wrap(text.Substring(end),columns,true);
        }
        static float TextHeight(string text,int size)
        {
            if(text.Length==0)return 0;
            int rows=1;
            foreach(char letter in text)if(letter=='\n')rows++;
            return rows*size*1.23f/TextUnitsPerMeter;
        }
        void DrawGripHud(FiveState s,string role,string owner,Color ownerColor,string instruction)
        {
            const int roleSize=24, ownerSize=30, cueSize=26;
            var possession=Wrap(owner,22,true);
            var cue=Wrap(instruction,25,true);
            float mapHalfHeight=mapWidth*7/15f;
            float headerBottom=mapCenter.y+mapHalfHeight+.025f;
            float ownerTop=mapCenter.y-mapHalfHeight-.022f;
            float roleHeight=TextHeight(role,roleSize);
            float ownerHeight=TextHeight(possession,ownerSize);
            float cueHeight=TextHeight(cue,cueSize);
            float cueTop=ownerTop-ownerHeight-.014f;
            float halfHeight=Mathf.Max(headerBottom+roleHeight,-cueTop+cueHeight)+.022f;
            Rect(Vector2.zero,.73f,halfHeight*2,Panel);
            DrawMap(s);
            Label(Vector2.up*(headerBottom+roleHeight*.5f),roleSize,role,Color.white);
            Label(Vector2.up*(ownerTop-ownerHeight*.5f),ownerSize,possession,ownerColor);
            Label(Vector2.up*(cueTop-cueHeight*.5f),cueSize,cue,Color.white);
        }
        static Rect RectExtents(Rect a,Rect b) => UnityEngine.Rect.MinMaxRect(
            Mathf.Min(a.xMin,b.xMin),Mathf.Min(a.yMin,b.yMin),Mathf.Max(a.xMax,b.xMax),Mathf.Max(a.yMax,b.yMax));

        public void Tick(bool visible)
        {
            bool active=visible&&game.Live!=null;
            if(root.gameObject.activeSelf!=active)root.gameObject.SetActive(active);
            if(!active)return;
            var s=game.Live;
            vertices.Clear();colors.Clear();indices.Clear();
            letters.Clear();
            string phase=game.IsDrill
                ?(s.drill.stage==FiveDrillStage.Prefix?"战术展开":s.drill.stage==FiveDrillStage.Decision?"持球决策":s.drill.stage==FiveDrillStage.Resolve?"观察结果":"回合结束")
                :s.phaseName;
            string role=(game.IsDrill?"即时演练":game.LiveRecord.PlayTitle)+"  ·  "+
                FiveRules.Number(s.controlled)+" "+FiveRules.Roles[s.controlled]+"\n"+phase;
            string owner=FiveCourtUI.Possession(s);
            if(game.IsDrill&&s.drill.stage==FiveDrillStage.Decision&&s.time-s.drill.decisionOpened<2.5f)
                owner="现在由你决定  ·  "+owner;
            if(game.Target>=0)owner+=game.Target==FiveActors.RimTarget?"  ·  投篮":"  ·  传给 "+FiveRules.Number(game.Target);
            if(game.Visuals.ArrivalOpacity>0&&(!game.IsDrill||s.drill.stage==FiveDrillStage.Prefix))owner+="  ·  已到位";
            Color ownerColor=s.holder==s.controlled?new Color(1,.86f,.64f):Color.white;
            string instruction=game.IsDrill?"":FiveCoach.Cue(s,s.controlled)
                .Replace("按 Q","按 RT").Replace("C 重新组织","暂停后重新组织").Replace("C 可重新组织","暂停后可重新组织").Replace("V 看回放","暂停后看回放");
            if(gripLayout)DrawGripHud(s,role,owner,ownerColor,instruction.Trim());
            else
            {
                mapCenter=MapHome+offsets.map;
                DrawMap(s);
                string cue=Wrap(instruction.Trim(),27);
                var roleBox=BoxAt(RoleCenter+offsets.role,.43f,.073f);
                var ownerBox=BoxAt(PossessionCenter+offsets.status,Mathf.Clamp(.026f*owner.Length+.025f,.18f,.86f),.05f);
                var cueBox=BoxAt(CueCenter+offsets.status,Mathf.Min(.80f,.024f*Mathf.Min(27,instruction.Length)+.04f),.085f);
                Label(roleBox.center,22,role,Color.white);
                Label(ownerBox.center,28,owner,ownerColor);
                Label(cueBox.center,24,cue,Color.white);
                Rect(roleBox.center,roleBox.width,roleBox.height,Panel);
                Rect(ownerBox.center,ownerBox.width,ownerBox.height,Panel);
                if(cue.Length>0)Rect(cueBox.center,cueBox.width,cueBox.height,Panel);
                if(EditingLayout)
                {
                    frames[(int)Item.Map]=BoxAt(mapCenter,mapWidth+.014f,mapWidth*14/15+.014f);
                    frames[(int)Item.Role]=roleBox;
                    frames[(int)Item.Status]=cue.Length==0?ownerBox:RectExtents(ownerBox,cueBox);
                    DrawEditor();
                }
            }
            ink.Clear();ink.SetVertices(vertices);ink.SetColors(colors);ink.SetTriangles(indices,0);
            letters.Flush();
        }
    }
}
#endif
