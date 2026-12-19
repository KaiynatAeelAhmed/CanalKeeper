Shader "CanalKeeper/StylizedCanalWater"
{
    Properties
    {
        [Header(Water Colors)]
        _CleanColor ("Clean Shallow Color", Color) = (0.10, 0.72, 0.88, 1.0)
        _CleanDeepColor ("Clean Deep Color", Color) = (0.04, 0.44, 0.68, 1.0)
        _PollutedColor ("Polluted Shallow Color", Color) = (0.40, 0.31, 0.17, 1.0)
        _PollutedDeepColor ("Polluted Deep Color", Color) = (0.24, 0.19, 0.11, 1.0)
        _PollutionAmount ("Pollution Amount", Range(0, 1)) = 0.0

        [Header(Dual Scrolling Waves)]
        _WaveSpeed1 ("Wave 1 Speed (XY)", Vector) = (0.06, 0.48, 0, 0)
        _WaveSpeed2 ("Wave 2 Speed (XY)", Vector) = (-0.09, 0.31, 0, 0)
        _WaveScale ("Wave Tiling Scale", Float) = 1.45
        _WaveHeight ("Wave Vertex Height", Range(0, 0.2)) = 0.03
        _WaveNormalStrength ("Wave Normal Strength", Range(0, 1.5)) = 0.42

        [Header(Animated Edge Foam)]
        _FoamColor ("Foam Color", Color) = (0.95, 0.99, 1.0, 1.0)
        _EdgeFoamWidth ("Edge Foam Width", Range(0.01, 0.45)) = 0.14
        _FoamNoiseScale ("Foam Noise Scale", Float) = 5.5
        _FoamCrestStrength ("Wave Crest Foam", Range(0, 1)) = 0.25

        [Header(Sun Specular and Fresnel)]
        _SpecularColor ("Sun Specular Color", Color) = (1.0, 0.96, 0.86, 1.0)
        _SpecularPower ("Specular Sharpness", Range(8, 256)) = 96.0
        _SpecularIntensity ("Specular Intensity", Range(0, 3)) = 1.2
        _FresnelColor ("Sky Fresnel Tint", Color) = (0.68, 0.90, 1.0, 1.0)
        _FresnelPower ("Fresnel Power", Range(1, 8)) = 3.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CleanColor;
                half4 _CleanDeepColor;
                half4 _PollutedColor;
                half4 _PollutedDeepColor;
                half _PollutionAmount;

                float4 _WaveSpeed1;
                float4 _WaveSpeed2;
                float _WaveScale;
                float _WaveHeight;
                half _WaveNormalStrength;

                half4 _FoamColor;
                half _EdgeFoamWidth;
                float _FoamNoiseScale;
                half _FoamCrestStrength;

                half4 _SpecularColor;
                half _SpecularPower;
                half _SpecularIntensity;
                half4 _FresnelColor;
                half _FresnelPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            // Fast 2D hash & smooth value noise for stylized ripples and foam
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float DualWaveHeight(float2 worldXZ, float time)
            {
                float2 p1 = worldXZ * _WaveScale + time * _WaveSpeed1.xy;
                float2 p2 = worldXZ * (_WaveScale * 1.45) + time * _WaveSpeed2.xy;

                float w1 = sin(p1.y * 2.4 + p1.x * 1.1) * 0.5 + (ValueNoise(p1 * 1.3) - 0.5);
                float w2 = cos(p2.y * 2.9 - p2.x * 1.5) * 0.5 + (ValueNoise(p2 * 1.7) - 0.5);
                return (w1 + w2) * 0.5;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                float3 worldPos = posInputs.positionWS;

                // Apply gentle dual-wave vertical bob on the top surface of the canal mesh
                float topMask = saturate(IN.normalOS.y);
                float waveOffset = DualWaveHeight(worldPos.xz, _Time.y) * _WaveHeight * topMask;
                worldPos.y += waveOffset;

                OUT.positionWS = worldPos;
                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 worldXZ = IN.positionWS.xz;

                // Dual scrolling wave height & analytic normal perturbation
                float eps = 0.08;
                float hC = DualWaveHeight(worldXZ, t);
                float hX = DualWaveHeight(worldXZ + float2(eps, 0.0), t);
                float hZ = DualWaveHeight(worldXZ + float2(0.0, eps), t);

                float3 waveNormal = normalize(float3(
                    (hC - hX) * _WaveNormalStrength * 6.0,
                    1.0,
                    (hC - hZ) * _WaveNormalStrength * 6.0
                ));

                float3 N = normalize(lerp(normalize(IN.normalWS), waveNormal, saturate(IN.normalWS.y)));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Smoothly blend clean cyan-blue (0) to murky polluted brown (1)
                half pollution = saturate(_PollutionAmount);
                half3 shallowColor = lerp(_CleanColor.rgb, _PollutedColor.rgb, pollution);
                half3 deepColor = lerp(_CleanDeepColor.rgb, _PollutedDeepColor.rgb, pollution);

                // Canal center looks deeper, banks look shallower
                float bankDist = min(IN.uv.x, 1.0 - IN.uv.x);
                half depthFactor = smoothstep(0.04, 0.42, bankDist);
                half3 baseWater = lerp(shallowColor, deepColor, depthFactor);

                // Subtle dual-wave surface color variation
                half waveHighlight = saturate(hC * 0.5 + 0.5);
                baseWater = lerp(baseWater * 0.92h, baseWater * 1.08h, waveHighlight);

                // Main directional sun light + shadows
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 L = normalize(mainLight.direction);
                half NdotL = saturate(dot(N, L));
                half shadowAtten = lerp(0.55h, 1.0h, mainLight.shadowAttenuation);

                // Stylized diffuse + ambient sky fill
                half3 ambient = SampleSH(N) * 0.65h;
                half3 litWater = baseWater * (ambient + mainLight.color * (0.45h + 0.55h * NdotL) * shadowAtten);

                // Fresnel sky reflection (stronger on clean water, duller on polluted water)
                half fresnel = pow(1.0h - saturate(dot(N, V)), _FresnelPower);
                half3 fresnelTint = lerp(_FresnelColor.rgb, _PollutedColor.rgb * 1.2h, pollution * 0.75h);
                litWater = lerp(litWater, fresnelTint, fresnel * lerp(0.42h, 0.16h, pollution));

                // Sun specular highlights + crisp stylized sparkle
                float3 H = normalize(L + V);
                half NdotH = saturate(dot(N, H));
                half specSmooth = pow(NdotH, _SpecularPower);
                half specSparkle = smoothstep(0.92h, 0.985h, pow(NdotH, _SpecularPower * 0.35h)) * 0.45h;
                half specMask = lerp(1.0h, 0.32h, pollution) * shadowAtten;
                half3 specular = _SpecularColor.rgb * mainLight.color * (specSmooth + specSparkle) * _SpecularIntensity * specMask;

                // Animated white edge foam along both canal banks + gentle wave crests
                float2 foamUV1 = worldXZ * (_FoamNoiseScale * 0.35) + t * float2(0.12, 0.55);
                float2 foamUV2 = worldXZ * (_FoamNoiseScale * 0.55) + t * float2(-0.16, 0.38);
                float foamNoise = ValueNoise(foamUV1) * 0.6 + ValueNoise(foamUV2) * 0.4;

                float edgeMask = 1.0 - smoothstep(0.0, _EdgeFoamWidth, bankDist + (foamNoise - 0.5) * _EdgeFoamWidth * 0.85);
                half edgeFoam = smoothstep(0.32, 0.55, edgeMask);

                // Subtle scrolling foam streaks on wave crests
                half crestFoam = smoothstep(0.76, 0.92, waveHighlight * 0.65 + foamNoise * 0.45) * _FoamCrestStrength;
                half totalFoam = saturate(edgeFoam + crestFoam);

                // Foam stays crisp white on clean water, slightly dingier when polluted
                half3 foamCol = lerp(_FoamColor.rgb, half3(0.76, 0.72, 0.62), pollution * 0.65h);
                half3 finalColor = lerp(litWater + specular, foamCol, totalFoam);

                // Apply Unity scene horizon fog
                finalColor = MixFog(finalColor, IN.fogFactor);

                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
