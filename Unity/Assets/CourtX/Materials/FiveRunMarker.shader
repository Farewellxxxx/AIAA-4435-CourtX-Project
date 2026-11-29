Shader "CourtX/Running marker"
{
    Properties
    {
        _Fill ("Fill", Color) = (0.53,0.96,0.72,1)
        _ScreenMark ("Screen mark", Float) = 0
        _TaskZone ("Task zone", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 local : TEXCOORD0;
                float2 band : TEXCOORD1;
            };
            fixed4 _Fill;
            float _ScreenMark;
            float _TaskZone;

            Varyings vert(float4 vertex : POSITION, float2 band : TEXCOORD1)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(vertex);
                o.local = vertex.xy * 2.0;
                o.band = band;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                if (_ScreenMark < .5 && i.band.x > .5)
                {
                    float fade = 1 - smoothstep(0,1,i.band.y);
                    return fixed4(_Fill.rgb,lerp(.21,.26,_TaskZone) * fade);
                }
                float2 p = i.local;
                if (_ScreenMark > .5)
                {
                    float2 shaft = abs(p - float2(0,-.15)) - float2(.078,.49);
                    float2 bar = abs(p - float2(0,.34)) - float2(.67,.078);
                    float d = min(max(shaft.x,shaft.y), max(bar.x,bar.y));
                    float feather = max(fwidth(d),.002);
                    float fill = saturate(.5 - d/feather);
                    float outline = saturate(.5 - (d-.065)/feather);
                    return fixed4(lerp(fixed3(.055,.09,.085),_Fill.rgb,fill),outline);
                }
                // All paint and falloff extend inward from the one-metre arrival boundary.
                float inside = .82 - length(p);
                float aa = max(fwidth(inside),.002);
                float coverage = saturate(.5 + inside/aa);
                float edge = saturate(.5 + (.036 - inside)/aa);
                float glow = .32 * (1 - smoothstep(.036,.13,inside));
                glow = max(glow,_TaskZone * lerp(.16,.10,smoothstep(0,.82,inside)));
                return fixed4(lerp(_Fill.rgb,1,.20*edge), coverage*max(.94*edge,glow));

            }
            ENDCG
        }
    }
}
