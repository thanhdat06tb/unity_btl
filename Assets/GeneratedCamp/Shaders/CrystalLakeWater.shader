Shader "Custom/CrystalLakeWater"
{
    Properties
    {
        _ShallowColor ("Shallow Water Color", Color) = (0.06, 0.52, 0.64, 0.62)
        _DeepColor ("Deep Water Color", Color) = (0.015, 0.22, 0.44, 0.92)
        _WaveCrestColor ("Wave Crest Color", Color) = (0.36, 0.82, 0.94, 1.0)
        _SkyReflectColor ("Sky Reflection Color", Color) = (0.45, 0.76, 0.96, 1.0)
        _WaveScale ("Wave Scale", Float) = 0.36
        _WaveSpeed ("Wave Speed", Float) = 0.68
        _SparkleIntensity ("Sun Sparkle", Float) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 color : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _WaveCrestColor;
                float4 _SkyReflectColor;
                float _WaveScale;
                float _WaveSpeed;
                float _SparkleIntensity;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbmWater(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);

                for (int i = 0; i < 4; i++)
                {
                    v += amp * vnoise(p);
                    p = mul(rot, p) * 2.08;
                    amp *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.positionWS.xz * _WaveScale;
                float t = _Time.y * _WaveSpeed;

                float eps = 0.065;
                float hC = fbmWater(uv + float2(t, t * 0.65)) + fbmWater(uv * 1.48 - float2(t * 0.85, -t * 0.55));
                float hX = fbmWater(uv + float2(eps + t, t * 0.65)) + fbmWater((uv + float2(eps, 0.0)) * 1.48 - float2(t * 0.85, -t * 0.55));
                float hZ = fbmWater(uv + float2(t, eps + t * 0.65)) + fbmWater((uv + float2(0.0, eps)) * 1.48 - float2(t * 0.85, -t * 0.55));

                float3 N = normalize(float3((hC - hX) * 2.4, 1.0, (hC - hZ) * 2.4));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.0);
                float depthFactor = saturate(IN.color.a * 1.3);

                float3 waterBody = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);
                float waveRidge = smoothstep(0.86, 1.30, hC);
                waterBody = lerp(waterBody, _WaveCrestColor.rgb, waveRidge * 0.34);

                float3 finalCol = lerp(waterBody, _SkyReflectColor.rgb, fresnel * 0.52);

                float spec = pow(saturate(dot(N, H)), 100.0) * _SparkleIntensity;
                finalCol += mainLight.color * spec;

                float shoreWave = sin(IN.color.a * 26.0 - _Time.y * 2.3) * 0.5 + 0.5;
                float shoreFoam = smoothstep(0.20, 0.03, IN.color.a) * smoothstep(0.0, 0.04, IN.color.a) * shoreWave;
                finalCol = lerp(finalCol, float3(0.94, 0.98, 1.0), shoreFoam * 0.42);

                float alpha = lerp(_ShallowColor.a, _DeepColor.a, depthFactor) * smoothstep(0.0, 0.15, IN.color.a);
                return half4(finalCol, saturate(alpha));
            }
            ENDHLSL
        }
    }
}