// Tempulli i Humbur - shiriti i theksit të pengesave (Faza 1 e zgjimit).
// Ngjyrë e plotë (HDR, për bloom), pa dritë dhe PA MJEGULL: pengesa dallohet nga larg edhe në botët me mjegull të dendur.
// URP, pa compute dhe pa veçori që WebGL s'i ka.
Shader "Tempulli/Theksi"
{
    Properties
    {
        [HDR] _EmissionColor ("Ngjyra", Color) = (2.4, 1.7, 0.6, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Theksi"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EmissionColor;
            CBUFFER_END

            struct Hyrja { float4 pozicioni : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Dalja { float4 pozicioni : SV_POSITION; };

            Dalja vert(Hyrja i)
            {
                Dalja o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.pozicioni = TransformObjectToHClip(i.pozicioni.xyz);
                return o;
            }

            half4 frag(Dalja i) : SV_Target { return half4(_EmissionColor.rgb, 1); }
            ENDHLSL
        }

        // thellësia (për efektet që e lexojnë)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EmissionColor;
            CBUFFER_END

            struct Hyrja { float4 pozicioni : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Dalja { float4 pozicioni : SV_POSITION; };

            Dalja vert(Hyrja i)
            {
                Dalja o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.pozicioni = TransformObjectToHClip(i.pozicioni.xyz);
                return o;
            }

            half frag(Dalja i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
