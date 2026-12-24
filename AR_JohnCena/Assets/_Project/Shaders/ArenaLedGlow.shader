// Plain glowing LED strip that follows the LED brightness.
Shader "ARJohnCena/LedStrip"
{
    Properties { [HDR] _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color; half _ArenaLedGlow;
            float4 vert(float4 v:POSITION):SV_POSITION { return UnityObjectToClipPos(v); }
            half4 frag():SV_Target { return half4(_Color.rgb*(0.1+0.9*_ArenaLedGlow),1); }
            ENDCG
        }
    }
}
