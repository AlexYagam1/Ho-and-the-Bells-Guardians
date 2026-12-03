Shader "HoAndGrao/WovenGlow"
{
    Properties
    {
        _BaseColor("Cor do fio", Color)=(0.2,1,0.7,1)
        _EmissionColor("Brilho", Color)=(0.2,1,0.7,1)
        _Smoothness("Suavidade", Range(0,1))=0.15
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Smoothness;
            CBUFFER_END
            Varyings vert(Attributes input){Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.uv=input.uv;return output;}
            half4 frag(Varyings input):SV_Target
            {
                half thread=0.82+0.18*sin((input.uv.x+input.uv.y)*65+_Time.y*2);
                half pulse=0.45+0.12*sin(_Time.y*2.2);
                return half4(_BaseColor.rgb*thread+_EmissionColor.rgb*pulse,1);
            }
            ENDHLSL
        }
    }
}
