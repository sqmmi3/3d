Shader "Custom/WaterShader"
{
    Properties
    {
        _Cube("Skybox Cubemap", CUBE) = "" {}
        _BaseColor("Base Color", Color) = (0.1, 0.4, 0.6, 0.5)
        _WaveSpeed("Wave Speed", Float) = 1.0
        _WaveScale("Wave Scale", Float) = 0.5
        _Amplitude("Wave Amplitude", Float) = 0.2
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            samplerCUBE _Cube;
            float4 _BaseColor;
            float _WaveSpeed;
            float _WaveScale;
            float _Amplitude;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            float waveHeight(float x, float z, float t)
            {
                return sin(x * _WaveScale + t * _WaveSpeed) * _Amplitude +
                       cos(z * _WaveScale * 0.7 + t * _WaveSpeed * 0.5) * (_Amplitude * 0.6);
            }

            float3 calculateNormal(float3 pos, float t)
            {
                float e = 0.01;
                float x = pos.x;
                float z = pos.z;

                float h = waveHeight(x, z, t);
                float hx = waveHeight(x + e, z, t);
                float hz = waveHeight(x, z + e, t);

                float3 pA = float3(x, h, z);
                float3 pB = float3(x + e, hx, z);
                float3 pC = float3(x, hz, z + e);

                return normalize(cross(pB - pA, pC - pA));
            }

            v2f vert (appdata v)
            {
                v2f o;
                float t = _Time.y;

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                float height = waveHeight(worldPos.x, worldPos.z, t);
                float waveOffset = 0.6;
                worldPos.y += height + waveOffset;

                o.worldPos = worldPos;
                o.normal = calculateNormal(worldPos, t);

                o.pos = UnityObjectToClipPos(float4(worldPos, 1));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 reflected = reflect(-viewDir, i.normal);

                fixed4 reflection = texCUBE(_Cube, reflected);
                fixed4 refraction = _BaseColor;

                float fresnel = saturate(dot(viewDir, i.normal));
                float reflectWeight = 1.0 - fresnel;

                fixed4 finalColor = lerp(refraction, reflection, reflectWeight);
                finalColor.a = _BaseColor.a;

                return finalColor;
            }
            ENDCG
        }
    }

    FallBack "Transparent/Diffuse"
}
