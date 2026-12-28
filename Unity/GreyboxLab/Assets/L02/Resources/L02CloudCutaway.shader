Shader "Hidden/WhiteTiger/CloudCutaway"
{
    Properties { _Color ("Cloud ink", Color)=(1,1,1,1) }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct Varyings { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings vert(appdata_base i)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.normal=UnityObjectToWorldNormal(i.normal);
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                // Retain the vertical edges so the landing plane can still be read.
                return fixed4(_Color.rgb,lerp(.53,.13,saturate(abs(i.normal.y))));
            }
            ENDCG
        }
    }
}
