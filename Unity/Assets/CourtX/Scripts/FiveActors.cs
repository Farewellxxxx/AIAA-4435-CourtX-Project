using UnityEngine;
namespace CourtX
{
    public sealed class FiveActors
    {
        readonly FiveCourtGame game;
        readonly LineRenderer ring;
        readonly Transform guide,screenMark;
        public static readonly Color RunTint=new Color(.34f,.85f,.70f);
        static Mesh ringMesh;
        FiveState round;
        Vector2 previousWaypoint;
        bool wasApproaching;
        float arrivalTime=float.NegativeInfinity;

        public float ArrivalOpacity=>round==null?0:Mathf.Clamp01((arrivalTime+1.05f-round.time)/.45f);

        public FiveActors(FiveCourtGame owner)
        {
            game=owner;if(!owner.player||!owner.indicatorMaterial)return;
            ring=MakeRing("Selected pass receiver",.46f,new Color(.81f,.93f,.5f));
            ring.gameObject.SetActive(false);
            var material=Resources.Load<Material>("FiveRunMarker");
            var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            guide=MakeMarker("Suggested tactical area",material,GroundMesh(quad),false);
            guide.localRotation=Quaternion.Euler(90,0,0);
            // The shader's outer edge at local radius .41 is the gameplay boundary.
            float diameter=2f*FiveCoach.PlayerArrival/.82f;
            guide.localScale=new Vector3(diameter,diameter,1f);
            screenMark=MakeMarker("Set screen",material,quad,true);
            screenMark.localScale=Vector3.one*.74f;
        }
        LineRenderer MakeRing(string name,float radius,Color color)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(game.transform,false);
            var line=obj.AddComponent<LineRenderer>();
            line.sharedMaterial=game.indicatorMaterial;
            var tint=new MaterialPropertyBlock();
            tint.SetColor("_Color",color);
            line.SetPropertyBlock(tint);
            line.useWorldSpace=false;
            line.loop=true;
            line.widthMultiplier=.035f;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.positionCount=48;
            for(int i=0;i<48;i++){float a=i*2*Mathf.PI/48;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}return line;
        }
        static Mesh GroundMesh(Mesh quad)
        {
            if(ringMesh)return ringMesh;
            // Local -Z is up after the marker is laid flat. Height stays in world metres.
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || COURTX_QUEST)
            const float rimHeight=1.02f;
#else
            const float rimHeight=.13f;
#endif
            const int segments=64;
            var verts=new System.Collections.Generic.List<Vector3>(quad.vertices);
            var indices=new System.Collections.Generic.List<int>(quad.triangles);
            // The first coordinate selects the rim; the second runs from floor to waist.
            var band=new System.Collections.Generic.List<Vector2>();
            for(int i=0;i<verts.Count;i++)band.Add(Vector2.zero);
            int first=verts.Count;
            for(int i=0;i<=segments;i++)
            {
                float a=i*2*Mathf.PI/segments;
                var rim=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*.41f;
                verts.Add(rim);verts.Add(rim+Vector3.back*rimHeight);
                band.Add(Vector2.right);band.Add(Vector2.one);
                if(i==segments)break;
                int k=first+2*i;
                indices.Add(k);indices.Add(k+2);indices.Add(k+1);
                indices.Add(k+1);indices.Add(k+2);indices.Add(k+3);
            }
            ringMesh=new Mesh{name="Run target with soft rim"};
            ringMesh.SetVertices(verts);ringMesh.SetUVs(1,band);ringMesh.SetTriangles(indices,0);
            return ringMesh;
        }
        Transform MakeMarker(string name,Material material,Mesh quad,bool screen)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(game.transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=quad;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            var properties=new MaterialPropertyBlock();
            properties.SetFloat("_ScreenMark",screen?1f:0f);
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || COURTX_QUEST)
            if(!screen)properties.SetFloat("_TaskZone",1f);
#endif
            properties.SetColor("_Fill",screen?Color.white:RunTint);
            renderer.SetPropertyBlock(properties);
            obj.SetActive(false);
            return obj.transform;
        }

        void UpdateWaypoint(FiveState s)
        {
            if(!guide)return;
            var position=s.positions[s.controlled];
            if(round!=s)
            {
                round=s;
                arrivalTime=float.NegativeInfinity;
                wasApproaching=false;
            }
            // Tick can advance a via point or open the assessment decision before this view updates.
            if(wasApproaching&&Vector2.Distance(position,previousWaypoint)<=FiveCoach.PlayerArrival)
                arrivalTime=s.time;
            bool show=game.ShowRunTarget;
            wasApproaching=show;
            guide.gameObject.SetActive(show);
            if(show)
            {
                previousWaypoint=FiveCoach.RunTarget(s);
                guide.position=FiveRules.World(previousWaypoint,.035f);
            }

            int defender=FiveCoach.ActiveScreened(s);
            bool set=game.Practicing&&FiveCourtView.ShowBallScreenMark(s)&&defender>=0;
            screenMark.gameObject.SetActive(set);
            if(set)
            {
                var toward=(s.positions[5+defender]-s.screenPoint).normalized;
                if(toward.sqrMagnitude<.01f)toward=Vector2.right;
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || COURTX_QUEST)
                // Keep the stem between O5's shoes and the crossbar in front of his toes.
                screenMark.position=FiveRules.World(s.screenPoint+toward*.30f,.04f);
#else
                // Offset along the face of the screen so neither player's shoes cover the crossbar.
                var along=new Vector2(-toward.y,toward.x);
                if(Vector2.Dot(along,s.positions[s.controlled]-s.screenPoint)<0)along=-along;
                screenMark.position=FiveRules.World(s.screenPoint+toward*.43f+along*.53f,.04f);
#endif
                screenMark.rotation=Quaternion.LookRotation(Vector3.up,FiveRules.World(toward));
            }
        }
        public const int RimTarget=10;
#if COURTX_QUEST || UNITY_EDITOR
        // Pick from the hand's aim pose. The ray is independent of both eyes.
        public static int PickRayTarget(Ray ray,FiveState state,bool includeRim=true)
        {
            if(state==null||ray.direction.sqrMagnitude<.0001f)return -1;
            var direction=ray.direction.normalized;
            int target=-1;
            float bestScore=1, bestDepth=float.PositiveInfinity;
            void Consider(int id,Vector3 point,float radius)
            {
                var offset=point-ray.origin;
                float along=Vector3.Dot(offset,direction);
                if(along<=.03f)return;
                float distance=(offset-direction*along).magnitude;
                float score=distance/(radius+along*.012f);
                if(score<=1&&(score<bestScore-.015f||(Mathf.Abs(score-bestScore)<=.015f&&along<bestDepth)))
                {
                    bestScore=score;bestDepth=along;target=id;
                }
            }
            if(includeRim)Consider(RimTarget,FiveRules.World(FiveFlight.Rim,FiveFlight.RimHeight),.28f);
            var horizontal=new Vector2(direction.x,direction.z);
            for(int i=0;i<5;i++)
            {
                if(i==state.controlled)continue;
                var center=FiveRules.World(state.positions[i],1.15f);
                // Find the point of closest approach to the vertical body segment.
                float height=ray.origin.y;
                if(horizontal.sqrMagnitude>.0001f)
                {
                    var gap=new Vector2(center.x-ray.origin.x,center.z-ray.origin.z);
                    height+=direction.y*Vector2.Dot(gap,horizontal)/horizontal.sqrMagnitude;
                }
                else height=direction.y>0?1.70f:.25f;
                center.y=Mathf.Clamp(height,.25f,1.70f);
                Consider(i,center,.32f);
            }
            return target;
        }
#endif
        public static Vector2 Crosshair(Camera eye)=>eye?eye.pixelRect.center:new Vector2(Screen.width,Screen.height)*.5f;
        public static int PickTarget(Camera eye,FiveState state,bool includeRim=true)
        {
            if(!eye||state==null)return -1;
            Vector2 cursor=Crosshair(eye);
            var rim=FiveRules.World(FiveFlight.Rim,FiveFlight.RimHeight);
            var hoop=eye.WorldToScreenPoint(rim);
            float radius=Vector2.Distance(hoop,eye.WorldToScreenPoint(rim+eye.transform.right*.24f));
            float best=1.001f;int chosen=-1;
            if(includeRim&&hoop.z>=eye.nearClipPlane&&hoop.z<=eye.farClipPlane)
            {
                float score=Vector2.Distance(cursor,hoop)/(radius+eye.pixelHeight*.02f);
                if(score<best){best=score;chosen=RimTarget;}
            }
            for(int i=0;i<5;i++)if(i!=state.controlled)
            {
                var chest=FiveRules.World(state.positions[i],1.15f);
                var feet=chest-Vector3.up*.9f;
                var head=chest+Vector3.up*.55f;
                var forward=eye.transform.forward;
                float feetDepth=Vector3.Dot(feet-eye.transform.position,forward);
                float headDepth=Vector3.Dot(head-eye.transform.position,forward);
                if(Mathf.Max(feetDepth,headDepth)<eye.nearClipPlane||
                   Mathf.Min(feetDepth,headDepth)>eye.farClipPlane)continue;

                // Project only the visible body segment. A point behind the eye
                // otherwise projects onto the opposite side of the crosshair.
                float depthSpan=headDepth-feetDepth;
                if(Mathf.Abs(depthSpan)>.00001f)
                {
                    var axis=head-feet;
                    head+=axis*((Mathf.Clamp(headDepth,eye.nearClipPlane,eye.farClipPlane)-headDepth)/depthSpan);
                    feet+=axis*((Mathf.Clamp(feetDepth,eye.nearClipPlane,eye.farClipPlane)-feetDepth)/depthSpan);
                }
                var low=eye.WorldToScreenPoint(feet);
                var high=eye.WorldToScreenPoint(head);
                float along;
                float distance=FiveRules.SegmentDistance(cursor,low,high,out along);
                // Screen-space interpolation is perspective-corrected to measure
                // the silhouette width at the same depth as the nearest body point.
                float worldAlong=eye.orthographic?along:
                    along*low.z/Mathf.Lerp(high.z,low.z,along);
                var nearest=Vector3.Lerp(feet,head,worldAlong);
                float width=Vector2.Distance(eye.WorldToScreenPoint(nearest),
                    eye.WorldToScreenPoint(nearest+eye.transform.right*.32f));
                float score=distance/(width+eye.pixelHeight*.011f);
                if(score<best){best=score;chosen=i;}
            }
            return chosen;
        }
        public void Apply()
        {
            var s=game.Live;if(s==null)return;
            for(int i=0;i<game.actors.Length;i++)
            {
                var actor=game.actors[i];if(!actor)continue;actor.gameObject.SetActive(i!=s.controlled);
                actor.transform.position=FiveRules.World(s.positions[i]);
                if(s.facing[i].sqrMagnitude>.01f)actor.transform.rotation=Quaternion.LookRotation(FiveRules.World(s.facing[i]));
                actor.Action=i>=5?Vector2.Distance(s.positions[i],s.Ball)<2?ActorAction.HandsUp:ActorAction.Slide:s.holder==i?ActorAction.Dribble:ActorAction.Space;
                if(s.screenActive&&s.screener==i)actor.Action=ActorAction.Screen;
                if(s.flight!=null&&s.flight.to==i)actor.Action=ActorAction.Receive;
                if(s.flight?.shot==true&&s.flight.from==i)actor.Action=ActorAction.Shoot;
            }
            if(game.ball)
            {
                game.ball.isKinematic=true;game.ball.detectCollisions=false;
                float height=s.flight!=null?s.flight.Height:s.madeBasket?2.5f:.25f+Mathf.Abs(Mathf.Sin(s.time*6))* .85f;
                Vector2 position=s.Ball;if(s.holder>=0)position+=s.facing[s.holder]*.45f;
                game.ball.position=FiveRules.World(position,height);
            }
            if(ring)
            {
                ring.gameObject.SetActive(game.Target>=0&&game.Practicing);
                if(game.Target==RimTarget)ring.transform.position=FiveRules.World(FiveFlight.Rim,FiveFlight.RimHeight);
                else if(game.Target>=0)ring.transform.position=FiveRules.World(s.positions[game.Target],.04f);
            }
            UpdateWaypoint(s);
        }
    }
}
