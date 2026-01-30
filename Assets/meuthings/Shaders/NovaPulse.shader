Shader "Shaman/NovaPulse"
{
    Properties
    {
        _Color ("Ring Color", Color) = (0, 0.8, 1, 1)
        _CoreColor ("Core Color", Color) = (1, 1, 1, 1)
        _Progress ("Pulse Progress", Range(0, 1)) = 0
        _RingWidth ("Ring Width", Range(0.01, 0.5)) = 0.1
        _EdgeSoftness ("Edge Softness", Range(0.01, 0.3)) = 0.05
        _Intensity ("Intensity", Range(0.5, 5)) = 2
        _PulseAlpha ("Overall Alpha", Range(0, 1)) = 1
        _DistortionStrength ("Distortion Strength", Range(0, 0.1)) = 0.02
        _WaveCount ("Wave Ripple Count", Range(1, 5)) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "NovaPulsePass"

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _CoreColor;
                half _Progress;
                half _RingWidth;
                half _EdgeSoftness;
                half _Intensity;
                half _PulseAlpha;
                half _DistortionStrength;
                half _WaveCount;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // UV'yi merkeze göre normalize et (-0.5 to 0.5 -> -1 to 1)
                float2 centeredUV = (input.uv - 0.5) * 2.0;

                // Merkeze olan mesafe (0-1 arası, köşelerde > 1)
                float dist = length(centeredUV);

                // Pulse progress'e göre ring pozisyonu
                // Progress 0 = merkez, Progress 1 = tam kenar
                float ringCenter = _Progress;

                // Ring mesafesi (merkeze ne kadar yakın)
                float ringDist = abs(dist - ringCenter);

                // Ring kenarlarını yumuşat
                float ringAlpha = 1.0 - smoothstep(0, _RingWidth + _EdgeSoftness, ringDist);

                // İç kısım için keskin kenar (sonar halkası efekti)
                float innerEdge = smoothstep(ringCenter - _RingWidth - _EdgeSoftness, ringCenter - _RingWidth, dist);
                float outerEdge = 1.0 - smoothstep(ringCenter + _RingWidth, ringCenter + _RingWidth + _EdgeSoftness, dist);

                // Ring mask
                float ringMask = innerEdge * outerEdge;

                // Dalgalanma efekti (iç halkalar)
                float ripple = 0;
                for (int i = 1; i <= (int)_WaveCount; i++)
                {
                    float ripplePos = ringCenter - (float(i) * 0.08);
                    if (ripplePos > 0)
                    {
                        float rippleDist = abs(dist - ripplePos);
                        float rippleWidth = _RingWidth * 0.3;
                        ripple += (1.0 - smoothstep(0, rippleWidth, rippleDist)) * (1.0 / float(i + 1));
                    }
                }

                // Ring'in ön kenarında parlama efekti
                float leadingEdgeGlow = 1.0 - smoothstep(ringCenter, ringCenter + _RingWidth * 0.5, dist);
                leadingEdgeGlow *= smoothstep(ringCenter - _RingWidth, ringCenter, dist);

                // Renk hesaplama
                half4 finalColor = _Color;

                // Ön kenarda daha parlak (core color blend)
                finalColor.rgb = lerp(_Color.rgb, _CoreColor.rgb, leadingEdgeGlow * 0.7);

                // Intensity uygula
                finalColor.rgb *= _Intensity;

                // Alpha hesapla
                float alpha = ringMask + ripple * 0.3;

                // Progress'e göre fade (başlangıçta ve sonda fade)
                float progressFade = smoothstep(0, 0.1, _Progress) * smoothstep(1.0, 0.8, _Progress);

                // Merkeze yakın olduğunda daha opak
                float centerFade = 1.0 - (_Progress * 0.3);

                alpha *= progressFade * centerFade * _PulseAlpha;

                // Çember dışını kırp
                alpha *= step(dist, 1.0);

                finalColor.a = saturate(alpha);

                // Fog uygula
                finalColor.rgb = MixFog(finalColor.rgb, input.fogFactor);

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
