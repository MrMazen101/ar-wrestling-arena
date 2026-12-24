// Audience. The colour of skin, hair and trousers is stored in the mesh. The shirt
// (vertex alpha = 1) uses the material colour. GPU instancing draws many people at once.
Shader "ARJohnCena/Crowd"
{
    Properties { _Color ("Shirt", Color) = (1,0,0,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd nolightmap
        #pragma multi_compile_instancing
        struct Input { half4 color:COLOR; };
        half4 _Color; half _ArenaBeamGlow;
        void surf(Input i, inout SurfaceOutput o)
        {
            o.Albedo=lerp(i.color.rgb,_Color.rgb,i.color.a);
            o.Emission=o.Albedo*0.12*_ArenaBeamGlow;
        }
        ENDCG
    }
    Fallback "Mobile/VertexLit"
}
