Shader "Hidden/WhiteTiger/MountainOutline"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            // Mark highlights in the otherwise opaque camera alpha for the lens.
            Blend SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Shapes[12];
            float4 _Markers[2];
            int _Count;
            float _Reveal;
            float _Found;

            struct Varyings { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.xy=v.vertex.xy;
                return o;
            }

            fixed4 frag(Varyings i):SV_Target
            {
                // Union of the foot, body and peaks. Do not draw internal seams.
                float sd=100;
                [loop] for(int n=0;n<_Count;n++)
                {
                    float4 part=_Shapes[n];
                    float2 p=i.xy-part.xy;
                    if(part.z<0) p=float2(p.x+p.y,p.x-p.y)*.70710678;
                    float2 q=abs(p)-abs(part.zw);
                    sd=min(sd,length(max(q,0))+min(max(q.x,q.y),0));
                }
                float dist=abs(sd);
                if(_Found>0)
                {
                    [unroll] for(int m=0;m<2;m++)
                    {
                        float2 delta=abs(i.xy-_Markers[m].xy);
                        dist=min(dist,abs(delta.x+delta.y-_Markers[m].z)*.70710678);
                    }
                }
                float rim=1-smoothstep(.03,.03+max(.01,fwidth(sd)),dist);
                float halo=1-smoothstep(0,.17,dist);
                float3 rgb=lerp(float3(1,.61,.09),float3(1,.91,.43),rim);
                return fixed4(rgb,_Reveal*max(rim,.52*halo));
            }
            ENDCG
        }
    }
}
