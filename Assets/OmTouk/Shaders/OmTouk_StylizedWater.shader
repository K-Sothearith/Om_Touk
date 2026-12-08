// Om Touk - simple stylized water for the Universal Render Pipeline (Unity 6 / URP 17).
// Opaque, single pass, no textures, no depth/opaque-texture reads and no animation:
//  - shallow -> deep blue-green gradient from the river edge to its centre (mesh UV.x = lateral offset in metres)
//  - light shore tint along the banks
//  - faceted (low-poly) normals from a hash of the world-space cell, giving soft sun glints
//  - cheap Fresnel sky tint and fog support
Shader "OmTouk/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Colour", Color) = (0.33, 0.78, 0.70, 1)
        _DeepColor ("Deep Colour", Color) = (0.05, 0.40, 0.52, 1)
        _EdgeColor ("Shore Tint", Color) = (0.72, 0.93, 0.86, 1)
        _SkyTint ("Sky Reflection Tint", Color) = (0.62, 0.80, 0.95, 1)
        _HalfWidth ("River Half Width (m)", Float) = 25
        _ShoreWidth ("Shore Tint Width (m)", Range(0.5, 10)) = 3
        _DepthFalloff ("Deep Colour Falloff", Range(0.05, 1)) = 0.6
        _FacetSize ("Facet Size (m)", Range(1, 20)) = 7
        _FacetStrength ("Facet Strength", Range(0, 0.5)) = 0.055
        _SpecPower ("Glint Sharpness", Range(8, 256)) = 48
        _SpecStrength ("Glint Strength", Range(0, 2)) = 0.22
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _FresnelStrength ("Fresnel Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _EdgeColor;
            half4 _SkyTint;
            float _HalfWidth;
            float _ShoreWidth;
            float _DepthFalloff;
            float _FacetSize;
            float _FacetStrength;
            float _SpecPower;
            float _SpecStrength;
            float _FresnelPower;
            float _FresnelStrength;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            float Hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Colour: shallow near the banks, deeper toward the centre (uv.y carries local half-width).
                float hw = input.uv.y > 0.1 ? input.uv.y : _HalfWidth;
                float lateral = abs(input.uv.x);
                float centre = saturate(1.0 - lateral / max(hw, 0.01));
                half3 col = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.0, _DepthFalloff, centre));
                float shore = smoothstep(hw - _ShoreWidth, hw, lateral);
                col = lerp(col, _EdgeColor.rgb, shore * 0.7);

                // Faceted normal: one random tilt per triangle of a world-space grid.
                float2 g = input.positionWS.xz / max(_FacetSize, 0.1);
                float2 cell = floor(g);
                float2 f = frac(g);
                float tri = step(1.0, f.x + f.y);
                float2 tilt = float2(Hash21(cell + tri * 13.7), Hash21(cell + 31.1 + tri * 7.3)) - 0.5;
                float3 n = normalize(float3(tilt.x * _FacetStrength * 2.0, 1.0, tilt.y * _FacetStrength * 2.0));

                float3 L = normalize(_MainLightPosition.xyz);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                float ndl = saturate(dot(n, L));

                half3 ambient = half3(unity_SHAr.w, unity_SHAg.w, unity_SHAb.w) + half3(unity_SHBr.z, unity_SHBg.z, unity_SHBb.z) / 3.0;
                ambient = max(ambient, half3(0.25, 0.30, 0.35));
                half3 lit = col * (ambient + _MainLightColor.rgb * (0.35 + 0.65 * ndl));

                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(n, H)), _SpecPower) * _SpecStrength;
                lit += _MainLightColor.rgb * spec;

                float fres = pow(1.0 - saturate(dot(n, V)), _FresnelPower) * _FresnelStrength;
                lit = lerp(lit, _SkyTint.rgb, fres);

                lit = MixFog(lit, input.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct DepthAttributes { float4 positionOS : POSITION; };
            struct DepthVaryings { float4 positionCS : SV_POSITION; };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(DepthVaryings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
