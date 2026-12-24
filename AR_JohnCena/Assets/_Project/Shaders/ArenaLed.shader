// LED screen: a moving colour background, a text mask and a grid of small LED dots.
Shader "ARJohnCena/LedScreen"
{
    Properties
    {
        _MainTex ("Text mask", 2D) = "black" {}
        _ColorA ("Background A", Color) = (0.02,0.05,0.2,1)
        _ColorB ("Background B", Color) = (0.05,0.25,0.9,1)
        _TextColor ("Text", Color) = (1,0.8,0.25,1)
        _Dots ("LED count (x,y)", Vector) = (150,50,0,0)
        _Scroll ("Text scroll speed", Float) = 0
        _UseReveal ("Wait for the name reveal (0 or 1)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; half4 _ColorA,_ColorB,_TextColor; float4 _Dots; float _Scroll; half _UseReveal;
            half _ArenaLedGlow,_ArenaNameReveal;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 screen:TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.screen=v.texcoord.xy;
                o.uv=TRANSFORM_TEX(v.texcoord,_MainTex); o.uv.x+=frac(_Time.y*_Scroll); return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float stripe=frac(i.screen.x*3+i.screen.y*1.2-_Time.y*0.25);
                half band=smoothstep(0,0.45,stripe)*smoothstep(1,0.55,stripe);
                half3 back=lerp(_ColorA.rgb,_ColorB.rgb,band*(0.35+0.65*i.screen.y));
                half shown=lerp(1,smoothstep(0,0.08,_ArenaNameReveal*1.1-i.screen.x),_UseReveal);
                half text=tex2D(_MainTex,i.uv).r*shown;
                half3 col=lerp(back,_TextColor.rgb*1.35,text);
                float2 g=i.screen*_Dots.xy; float2 d=frac(g)-0.5;
                half led=1-smoothstep(0.3,0.5,length(d));
                half far=saturate(max(fwidth(g.x),fwidth(g.y))*1.5);   // hide the dots when they get too small
                col*=lerp(0.35+0.9*led,0.85,far);
                return half4(col*(0.04+_ArenaLedGlow),1);
            }
            ENDCG
        }
    }
}
