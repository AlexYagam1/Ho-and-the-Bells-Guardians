Shader "HoAndGrao/BossWarning" {
 Properties { _BaseColor("Color",Color)=(1,.04,.01,.22) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A { float4 p:POSITION; }; struct V { float4 p:SV_POSITION; };
 CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
 V vert(A a){V o;o.p=TransformObjectToHClip(a.p.xyz);return o;}
 half4 frag(V i):SV_Target{return _BaseColor;}
 ENDHLSL
 } } }
