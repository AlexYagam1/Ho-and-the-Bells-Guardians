Shader "HoGrao/PortalSwirl"
{
    Properties { _BaseMap("Redemoinho",2D)="white"{} _BaseColor("Cor",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o; }
            half4 Frag(Varyings i):SV_Target
            {
                clip(.5-length(i.uv-.5));
                float a=_Time.y*.25,s=sin(a),c=cos(a);float2 uv=i.uv-.5;
                uv=mul(float2x2(c,-s,s,c),uv)+.5;
                half4 col=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv)*_BaseColor;
                col.rgb*=1.15;return col;
            }
            ENDHLSL
        }
    }
}
