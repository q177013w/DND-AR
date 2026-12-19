Shader "Bell/Enamel" {
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Input { float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tint:COLOR; };
 struct Output { float4 positionCS:SV_POSITION; half4 color:COLOR0; };
 Output vert(Input i){
    Output o;
    float3 pos=TransformObjectToWorld(i.positionOS.xyz);
    o.positionCS=TransformWorldToHClip(pos);
    float3 n=TransformObjectToWorldNormal(i.normalOS);
    float3 view=GetWorldSpaceNormalizeViewDir(pos);
    float3 key=normalize(float3(-.5,1,-.38));
    float diff=saturate(dot(n,key));
    float rim=pow(1-saturate(dot(view,n)),3.0)*saturate(n.y+.65);
    float spec=pow(saturate(dot(n,SafeNormalize(key+view))),17.0);
    float3 k=i.tint.rgb;
    float3 lit=k*(float3(.58,.58,.72)+diff*float3(.85,.76,.6))+float3(.12,.17,.22)*rim+spec*.18;
    o.color=half4(lerp(lit,k,i.tint.a),1);
    return o;
 }
 half4 frag(Output i):SV_Target {return i.color;}
 ENDHLSL
 }
 }
}
