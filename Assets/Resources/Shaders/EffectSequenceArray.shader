Shader "Purimai/EffectSequenceArray"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Frames ("Effect Frames", 2DArray) = "" {}
        _FrameIndex ("Frame Index", Float) = 0
        _Premult ("Premultiplied Alpha", Float) = 1
        _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D_ARRAY(_Frames);
    SAMPLER(sampler_Frames);

    CBUFFER_START(UnityPerMaterial)
        half4 _Color;
        float _FrameIndex;
        float _Premult;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        half4 color : COLOR;
        float2 uv : TEXCOORD0;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        half4 color : COLOR;
        float2 uv : TEXCOORD0;
    };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        output.positionCS = TransformObjectToHClip(input.positionOS);
        output.uv = input.uv;
        output.color = input.color * _Color;
        return output;
    }

    half4 Frag(Varyings input) : SV_Target
    {
        half4 col = SAMPLE_TEXTURE2D_ARRAY(_Frames, sampler_Frames, input.uv, _FrameIndex);
        col.rgb = lerp(col.rgb * col.a, col.rgb, (half)_Premult);
        col.rgb *= input.color.rgb * input.color.a;
        col.a *= input.color.a;
        return col;
    }
    ENDHLSL

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
        }

        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            Name "Universal2D"
            Tags
            {
                "LightMode" = "Universal2D"
            }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "UniversalForward"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}