// Spotlight beam. It fades at the edges of the cone, so it looks like light in smoke.
Shader "ARJohnCena/Beam"
{
    Properties { [HDR] _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color; half _ArenaBeamGlow;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 v:TEXCOORD1; half a:TEXCOORD2; };
            v2f vert(appdata i)
            {
                v2f o; o.pos=UnityObjectToClipPos(i.vertex); o.n=UnityObjectToWorldNormal(i.normal);
                o.v=WorldSpaceViewDir(i.vertex); o.a=i.color.a; return o;
            }
            half4 frag(v2f i):SV_Target
            {
                half facing=abs(dot(normalize(i.n),normalize(i.v)));
                return half4(_Color.rgb,_Color.a*i.a*facing*facing*_ArenaBeamGlow);
            }
            ENDCG
        }
    }
}
