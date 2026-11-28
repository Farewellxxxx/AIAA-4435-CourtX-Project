#if COURTX_QUEST || UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CourtX
{
    // A single stereo mesh, in the same top-left coordinates as the 2D board.
    // Text, court lines and flat shapes share one draw call and painter's order.
    sealed class FiveQuestPanel
    {
        public const float Width = 1200, Height = 830;
        public readonly Transform Root;
        readonly FiveQuestGlyphs font;
        readonly Material material;
        readonly Mesh mesh;
        readonly List<Vector3> positions = new List<Vector3>(8192);
        readonly List<Vector2> uvs = new List<Vector2>(8192), sources = new List<Vector2>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> faces = new List<int>(16384), ordered = new List<int>(16384);
        readonly List<Caption> captions = new List<Caption>(80);

        struct Caption
        {
            public Rect rect;
            public string text;
            public Color color;
            public int before, size;
            public bool centered;
            public float baseline;
        }

        public FiveQuestPanel(string name = "Quest tactical board", int renderQueue = 3800)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            Root = obj.transform;
            Root.localScale = Vector3.one * (2.10f / Width);
            font = FiveQuestGlyphs.Shared;
            material = new Material(Resources.Load<Shader>("FiveQuestPanel"));
            material.mainTexture = font.Texture;
            material.SetInt("_ZTest", (int)CompareFunction.Always);
            material.renderQueue = renderQueue;
            mesh = new Mesh { name = "CourtX board surface" };
            mesh.MarkDynamic();
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            obj.SetActive(false);
        }

        public void Dispose()
        {
            if (Root) Destroy(Root.gameObject);
            Destroy(mesh);
            Destroy(material);
        }

        static void Destroy(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        public void Clear()
        {
            positions.Clear(); colors.Clear(); uvs.Clear(); sources.Clear();
            faces.Clear(); ordered.Clear(); captions.Clear();
        }

        int Vertex(Vector2 p, Color32 color, float source = 1, Vector2 uv = default)
        {
            int index = positions.Count;
            positions.Add(new Vector3(p.x - Width * .5f, Height * .5f - p.y, 0));
            colors.Add(color); sources.Add(new Vector2(source,0)); uvs.Add(uv);
            return index;
        }

        static void QuadIndices(List<int> indices, int i)
        {
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float source = 1)
        {
            int i = Vertex(a,color,source,Vector2.up);
            Vertex(b,color,source,Vector2.one); Vertex(c,color,source,Vector2.right); Vertex(d,color,source,Vector2.zero);
            QuadIndices(faces,i);
        }

        public void Box(Rect r, Color color, bool court = false)
        {
            Quad(r.min,new Vector2(r.xMax,r.yMin),r.max,new Vector2(r.xMin,r.yMax),color,court ? 2 : 1);
        }

        public void Court(Rect r)
        {
            material.SetTexture("_CourtTex", FiveCourtView.CourtTexture(r.size));
            float pad = FiveCourtInk.Pad;
            Box(new Rect(r.x-pad,r.y-pad,r.width+2*pad,r.height+2*pad),Color.white,true);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            var v = b-a;
            if (v.sqrMagnitude < .02f) return;
            var n = new Vector2(-v.y,v.x).normalized * (width * .5f);
            Quad(a+n,b+n,b-n,a-n,color);
        }

        static readonly Vector2[] Circle = MakeCircle();
        static Vector2[] MakeCircle()
        {
            var ring = new Vector2[28];
            for (int i=0;i<ring.Length;i++)
            {
                float t = i*2*Mathf.PI/ring.Length;
                ring[i] = new Vector2(Mathf.Cos(t),Mathf.Sin(t));
            }
            return ring;
        }

        public void Disc(Vector2 center, float radius, Color color)
        {
            int origin = Vertex(center,color);
            for (int i=0;i<Circle.Length;i++) Vertex(center+Circle[i]*radius,color);
            for (int i=0;i<Circle.Length;i++)
            {
                faces.Add(origin); faces.Add(origin+1+i); faces.Add(origin+1+(i+1)%Circle.Length);
            }
        }

        public void Text(Rect rect, string value, int size, Color color, bool centered = false)
        {
            if (!string.IsNullOrEmpty(value))
                captions.Add(new Caption { rect=rect, text=value, size=size, color=color, centered=centered, before=faces.Count,
                    baseline=centered ? rect.center.y+size*.36f : rect.y+size*.92f });
        }

        public void CenteredLines(Vector2 center, string value, int size, Color color)
        {
            if (string.IsNullOrEmpty(value)) return;
            int rows = 1;
            foreach (char c in value) if (c == '\n') rows++;
            float lineHeight = size * 1.23f;
            var rect = new Rect(center.x - Width, center.y - rows*lineHeight*.5f, 2*Width, rows*lineHeight);
            captions.Add(new Caption { rect=rect, text=value, size=size, color=color, centered=true, before=faces.Count,
                baseline=rect.yMin+lineHeight*.5f+size*.36f });
        }

        void Write(Caption caption)
        {
            var r=caption.rect;
            float scale=(float)caption.size/font.Size;
            float lineHeight=caption.size*1.23f;
            float baseline=caption.baseline;
            string value=caption.text;
            int start=0;
            while (start<value.Length && baseline<=r.yMax+1)
            {
                int end=start;
                float width=0;
                while (end<value.Length && value[end]!='\n')
                {
                    float advance=font[value[end]].advance*scale;
                    if (end>start && width+advance>r.width) break;
                    width+=advance; end++;
                }
                float x=caption.centered?r.center.x-width*.5f:r.x;
                for (int j=start;j<end;j++)
                {
                    var g=font[value[j]];
                    if (g.width>0 && g.height>0)
                    {
                        float left=x+g.left*scale, right=left+g.width*scale;
                        float top=baseline-g.top*scale, bottom=top+g.height*scale;
                        var color=(Color32)caption.color;
                        int i=Vertex(new Vector2(left,top),color,0,g.uvTopLeft);
                        Vertex(new Vector2(right,top),color,0,new Vector2(g.uvBottomRight.x,g.uvTopLeft.y));
                        Vertex(new Vector2(right,bottom),color,0,g.uvBottomRight);
                        Vertex(new Vector2(left,bottom),color,0,new Vector2(g.uvTopLeft.x,g.uvBottomRight.y));
                        QuadIndices(ordered,i);
                    }
                    x+=g.advance*scale;
                }
                start=end<value.Length && value[end]=='\n'?end+1:end;
                baseline+=lineHeight;
            }
        }

        public void Flush()
        {
            int index=0;
            foreach (var caption in captions)
            {
                while (index<caption.before) ordered.Add(faces[index++]);
                Write(caption);
            }
            while (index<faces.Count) ordered.Add(faces[index++]);
            mesh.Clear();
            mesh.SetVertices(positions); mesh.SetUVs(0,uvs); mesh.SetUVs(1,sources); mesh.SetColors(colors);
            mesh.SetTriangles(ordered,0,true);
        }
    }
}
#endif
