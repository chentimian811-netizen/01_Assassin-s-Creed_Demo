Shader "ACDemo/Veil"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(vertex.xyz);
                o.uv = uv;
                return o;
            }
            float hash(float2 p)
            {
                float3 p3 = frac(p.xyx * .1031);
                p3 += dot(p3,p3.yzx+33.33);
                return frac((p3.x+p3.y)*p3.z);
            }
            float mist(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1.),f.x),f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv=i.uv;
                float t=_Time.y*.36;
                float2 p=uv*float2(7,3)-float2(0,t);
                p.x+=mist(p*.73+t*.2)*1.3;
                float n=.52*mist(p)+.28*mist(p*2.4-t*.4)+.14*mist(p*5.)+.06*mist(p*12.);
                float rim=pow(abs(uv.x*2.-1.),4.)+pow(1.-uv.y,4.);
                float wisps=pow(saturate(n+.22*rim),3.);
                float3 color=lerp(float3(.14,.16,.17),float3(1.,.76,.38),saturate(wisps*2.6+rim*.33));
                return half4(color,saturate(.13+wisps*1.35+rim*.43));
            }
            ENDHLSL
        }
    }
}