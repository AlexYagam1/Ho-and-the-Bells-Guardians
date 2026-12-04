Shader "HoAndGrao/SafeBoundary" {
 Properties { _BaseColor("Color",Color)=(.2,.85,.7,.45) _Pulse("Pulse",Float)=0 }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;}; struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
 float4 _BaseColor;float _Pulse;
 V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=i.uv;return o;}
 half4 frag(V i):SV_Target{return half4(_BaseColor.rgb*(1+_Pulse*.5),_BaseColor.a*pow(saturate(1-i.uv.y),2)*(1+_Pulse));}
 ENDHLSL
 } }
}
