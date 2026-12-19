Shader "Bell/Arcana"
{
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Incantations"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attr { float3 pos:POSITION; float3 uv:TEXCOORD0; half4 color:COLOR; };
            struct Vars { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; half4 color:COLOR; };
            Vars Vert(Attr i)
            {
                Vars o;
                o.pos=TransformObjectToHClip(i.pos);
                o.color=i.color;
                o.uv=i.uv;
                return o;
            }
            half4 Frag(Vars i):SV_Target
            {
                float2 p=i.uv.xy;
                half intensity=half(i.color.a);
                half3 col=i.color.rgb;
                half opacity=0;
                if(i.uv.z>1.5)
                {
                    // The filament moves upwards inside each curved tongue.
                    float y=saturate(p.y);
                    float flicker=sin(y*14.0-_Time.y*12.0+2.0*p.x);
                    float x=abs(p.x+.14*flicker*(.35+y));
                    half hot=saturate(1.0-x*.92-y*.65+.045*flicker);
                    half mask=saturate((1.0-x)*3.3)*saturate((1.0-y)*4.0)*smoothstep(0.0,.21,y);
                    col=lerp(half3(.90,.024,.002),half3(1,.32,.008),saturate(hot*2.15-.32));
                    col=lerp(col,half3(1,.92,.35),saturate(hot*4.2-2.67));
                    intensity*=mask;
                    opacity=.76;
                }
                else if(i.uv.z>.5)
                {
                    half h=saturate(1.0-abs(p.x));
                    intensity*=h*h;
                }
                else
                {
                    half h=saturate(1.0-dot(p,p));
                    intensity*=h*h*h;
                }
                return half4(col*intensity,saturate(intensity*opacity));
            }
            ENDHLSL
        }
    }
}
