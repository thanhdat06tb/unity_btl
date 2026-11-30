Shader "Custom/CampWaterWave"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.16, 0.68, 0.76, 0.78)
        _DeepColor ("Deep Color", Color) = (0.04, 0.34, 0.54, 0.88)
        _WaveSpeed ("Wave Speed", Float) = 1.3
        _WaveFrequency ("Wave Frequency", Float) = 2.4
        _WaveAmplitude ("Wave Amplitude", Float) = 0.05
        _Smoothness ("Smoothness", Range(0, 1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float waveHeight : TEXCOORD1;
            };

            fixed4 _ShallowColor;
            fixed4 _DeepColor;
            float _WaveSpeed;
            float _WaveFrequency;
            float _WaveAmplitude;
            float _Smoothness;

            v2f vert(appdata v)
            {
                v2f o;
                float3 wPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float t = _Time.y * _WaveSpeed;
                float w1 = sin(wPos.x * _WaveFrequency + t) * cos(wPos.z * _WaveFrequency * 0.85 + t * 0.9);
                float w2 = sin((wPos.x + wPos.z) * (_WaveFrequency * 1.5) - t * 1.2) * 0.4;
                float wave = (w1 + w2) * _WaveAmplitude;

                v.vertex.y += wave;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.waveHeight = wave;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float ripple = sin(i.worldPos.x * (_WaveFrequency * 2.4) + t * 1.6) *
                               cos(i.worldPos.z * (_WaveFrequency * 2.4) - t * 1.3);
                float blendFactor = saturate(0.5 + ripple * 0.35 + i.waveHeight * 2.5);
                fixed4 col = lerp(_DeepColor, _ShallowColor, blendFactor);
                float spec = smoothstep(0.5, 0.95, ripple) * _Smoothness * 0.4;
                col.rgb += spec;
                return col;
            }
            ENDCG
        }
    }
}