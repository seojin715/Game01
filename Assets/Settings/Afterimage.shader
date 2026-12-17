// 잔상형 모션 블러 셰이더. AfterimageRendererFeature가 쓴다.
// 지금 화면(_BlitTexture)과 지난 화면(_AfterimageHistory)을 섞는다.
// 움직이는 것은 지난 자리가 남아 꼬리처럼 번지고, 멈춰 있는 것은 두 화면이 같아서 그대로 보인다.
// 선명 모드(_AfterimageSharp)면 지금 화면은 흐려지지 않고 그대로 보이고, 꼬리만 배경 쪽으로 옅어지며 조금씩 번진다.
Shader "ProjectZ/Afterimage"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "AfterimageBlend"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D_X(_AfterimageHistory);

            // 지난 화면을 얼마나 남길지 (0이면 지금 화면만, 1에 가까울수록 꼬리가 길다)
            float _AfterimageAmount;

            float _AfterimageSharp;      // 1이면 지금 화면은 그대로, 꼬리만 더한다
            float _AfterimageInverted;   // 1이면 화면 반전 중(흰 배경). 꼬리가 흰색 쪽으로 옅어진다
            float _AfterimageFreeze;     // 1이면 지난 화면만 그대로 보여 준다 (화면 멈춤)
            float2 _AfterimageBlurStep;  // 꼬리를 한 프레임마다 번지게 하는 거리 (uv)

            // 지난 화면을 가운데와 대각선 네 곳에서 읽어 평균 낸다. 프레임마다 반복되어 오래된 꼬리일수록 더 번진다.
            half4 SampleBlurredHistory(float2 uv)
            {
                float2 d = _AfterimageBlurStep;
                half4 sum = SAMPLE_TEXTURE2D_X(_AfterimageHistory, sampler_LinearClamp, uv);
                sum += SAMPLE_TEXTURE2D_X(_AfterimageHistory, sampler_LinearClamp, uv + float2( d.x,  d.y));
                sum += SAMPLE_TEXTURE2D_X(_AfterimageHistory, sampler_LinearClamp, uv + float2(-d.x,  d.y));
                sum += SAMPLE_TEXTURE2D_X(_AfterimageHistory, sampler_LinearClamp, uv + float2( d.x, -d.y));
                sum += SAMPLE_TEXTURE2D_X(_AfterimageHistory, sampler_LinearClamp, uv + float2(-d.x, -d.y));
                return sum * 0.2;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 current = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (_AfterimageFreeze > 0.5) return SAMPLE_TEXTURE2D_X(_AfterimageHistory, sampler_LinearClamp, uv);

                if (_AfterimageSharp < 0.5)
                {
                    // 예전 방식: 두 화면을 그대로 섞는다. (지금 화면도 같이 옅어진다)
                    half4 history = SAMPLE_TEXTURE2D_X(_AfterimageHistory, sampler_LinearClamp, uv);
                    return lerp(current, history, _AfterimageAmount);
                }

                // 선명 모드: 배경이 0이 되도록 바꿔서(반전 중이면 뒤집음) 지금 화면과 옅어진 꼬리 중 밝은 쪽을 쓴다.
                // 그래서 지금 화면은 그대로 선명하고, 꼬리는 빈 곳에만 남는다.
                half3 cur = current.rgb;
                half3 trail = SampleBlurredHistory(uv).rgb;
                if (_AfterimageInverted > 0.5) { cur = 1.0 - cur; trail = 1.0 - trail; }
                half3 result = max(cur, trail * _AfterimageAmount);
                if (_AfterimageInverted > 0.5) result = 1.0 - result;
                return half4(result, current.a);
            }
            ENDHLSL
        }
    }
}
