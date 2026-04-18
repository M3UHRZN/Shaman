Shader "Shaman/EnemyInstanced"
{
    Properties
    {
        _MainTex ("Sprite Sheet (fallback)", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "EnemyInstancedPass"

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Per-frame Texture2DArray: her slice = tek bir sprite frame
            // UV rect kaldirildi — UV her zaman (0,0)-(1,1)
            struct RenderData
            {
                float3 position;
                float scale;
                uint textureSlice;   // Texture2DArray slice (frame index)
                uint flipX;          // 0=normal, 1=yatay cevir (tek yonlu sprite'lar icin)
                uint _pad1;
                uint _pad2;
                float4 color;        // Tint / damage flash
            };

            #if defined(SHADER_API_D3D11) || defined(SHADER_API_D3D12) || defined(SHADER_API_XBOXONE) \
             || defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES3) \
             || defined(SHADER_API_METAL) || defined(SHADER_API_VULKAN)
                #define HAS_STRUCTURED_BUFFER 1
            #endif

            #ifdef HAS_STRUCTURED_BUFFER
                StructuredBuffer<RenderData> _RenderBuffer;
            #endif

            // Texture2DArray — her slice bir sprite frame
            TEXTURE2D_ARRAY(_SpriteArray);
            SAMPLER(sampler_SpriteArray);

            // Fallback tek texture
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _Cutoff;

            // Camera billboard
            float3 _CameraRight;
            float3 _CameraUp;

            // Texture2DArray aktif mi
            float _UseTextureArray;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                uint instanceID : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                nointerpolation uint texSlice : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                #ifdef HAS_STRUCTURED_BUFFER
                    RenderData data = _RenderBuffer[input.instanceID];

                    // Billboard quad pozisyonu (camera-facing)
                    float3 worldPos = data.position;
                    float s = data.scale;

                    float3 billboarded = worldPos
                        + _CameraRight * input.positionOS.x * s
                        + _CameraUp * input.positionOS.y * s;

                    output.positionCS = TransformWorldToHClip(billboarded);

                    // Per-frame slice: UV dogrudan quad UV'si (0-1), flipX ise X'i ters cevir
                    output.uv = input.uv;
                    if (data.flipX > 0) output.uv.x = 1.0 - output.uv.x;

                    output.color = data.color;
                    output.texSlice = data.textureSlice;
                #else
                    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                    output.uv = input.uv;
                    output.color = float4(1, 1, 1, 1);
                    output.texSlice = 0;
                #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texColor;
                if (_UseTextureArray > 0.5)
                {
                    texColor = SAMPLE_TEXTURE2D_ARRAY(_SpriteArray, sampler_SpriteArray, input.uv, input.texSlice);
                }
                else
                {
                    texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                }

                half4 finalColor = texColor * input.color;

                // Alpha cutoff
                clip(finalColor.a - _Cutoff);

                return finalColor;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
