Shader "CourtX/Running marker"
{
    Properties
    {
        _Fill ("Fill", Color) = (0.53,0.96,0.72,1)
        _ScreenMark ("Screen mark", Float) = 0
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
                if(_ScreenMark < .5 && i.band.x > .5) return fixed4(_Fill.rgb,.21*(1-smoothstep(0,1,i.band.y)));
                float2 p = i.local;
                float d = abs(length(p) - .82) - .026;
                if (_ScreenMark > .5)
                {
                    float2 shaft = abs(p - float2(0,-.15)) - float2(.055,.49);
                    float2 bar = abs(p - float2(0,.34)) - float2(.67,.055);
                    d = min(max(shaft.x,shaft.y), max(bar.x,bar.y));
                }
                float aa = max(fwidth(d),.002);
                float edge = saturate(.5 - d/aa);
                float glow = .32 * (1 - smoothstep(0,.14,max(0,d)));
                return fixed4(lerp(_Fill.rgb,1,.20*edge), max(.94*edge,glow));

            }
            ENDCG
        }
    }
}
