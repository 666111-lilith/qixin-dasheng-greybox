Shader "Hidden/WhiteTiger/SightLens"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Lens; // viewport centre, radius / screen height, dwell

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 src=tex2D(_MainTex,i.uv);
                float2 uv=i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y<0) uv.y=1-uv.y;
                #endif
                float radius=_Lens.z*_MainTex_TexelSize.w;
                float px=1/radius;
                float2 p=(uv-_Lens.xy)*_MainTex_TexelSize.zw*px;
                float r=length(p);
                float3 dark=src.rgb*float3(.36,.45,.54)+float3(.014,.038,.065);
                // A revealed silhouette remains readable beyond the circle.
                dark=lerp(src.rgb,dark,src.a);
                if(r>1.17) return fixed4(dark,1);

                float3 mint=float3(.44,1,.91), gold=float3(1,.84,.28);
                float3 lit=src.rgb*float3(.96,1,1.03)+float3(.035,.045,.06);
                float3 c=lerp(dark,lit,1-smoothstep(.86,1.08,r));
                c+=mint*.17*(1-smoothstep(0,.15,abs(r-.98)));
                float turn=atan2(p.x,p.y+.00001)/UNITY_TWO_PI;
                float sector=(frac(turn*12+.5)-.5)*UNITY_TWO_PI/12;
                float2 q=float2(abs(sin(sector))*r,cos(sector)*r-1.047);
                float glyph=abs(max(q.x*.866-q.y*.5-.020,q.y-.020));
                float ring=abs(r-1);
                c=lerp(c,mint,.54*(1-smoothstep(.002,.002+px,ring)));
                c=lerp(c,mint,1-smoothstep(.005,.005+px,glyph));

                // A clockwise trace shows continuous contact with the silhouette.
                if(_Lens.w>0 && frac(turn)<_Lens.w)
                    c=lerp(c,gold,1-smoothstep(.009,.009+px,abs(r-.944)));
                float2 a=abs(p);
                float crosshair=max(min(a.x,a.y)-.009,abs(max(a.x,a.y)-.114)-.061);
                float mark=min(crosshair,a.x+a.y-.023);
                c=lerp(c,float3(.19,.28,.22),.8*(1-smoothstep(px,2*px,mark)));
                c=lerp(c,gold,1-smoothstep(0,px,mark));
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
