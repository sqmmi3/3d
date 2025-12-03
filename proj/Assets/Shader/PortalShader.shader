Shader "Custom/Portal"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "purple" {}
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _Color ("Color", Color) = (0.5, 0.1, 0.8, 1)
        _Speed ("Speed", Float) = 1.0
        _Distortion ("Distortion", Float) = 0.1
        _EdgeGlow ("Edge Glow", Float) = 2.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Blend One One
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
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
                float3 normal : TEXCOORD3;
                float2 screenUV : TEXCOORD4;
            };

            sampler2D _MainTex;
            sampler2D _NoiseTex;
            sampler2D _CameraDepthTexture;
            float4 _Color;
            float _Speed;
            float _Distortion;
            float _EdgeGlow;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = normalize(UnityWorldSpaceViewDir(o.worldPos));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.screenUV = ComputeScreenPos(o.vertex).xy;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Animated noise pattern
                float2 uv1 = i.uv * 2.0 + _Time.x * _Speed;
                float2 uv2 = i.uv * 3.0 - _Time.x * _Speed * 0.7;
                
                float noise1 = tex2D(_NoiseTex, uv1).r;
                float noise2 = tex2D(_NoiseTex, uv2).r;
                float combinedNoise = (noise1 + noise2) * 0.5;
                
                // Distortion effect
                float2 distortedUV = i.uv + (combinedNoise - 0.5) * _Distortion;
                float4 texColor = tex2D(_MainTex, distortedUV) * _Color;
                
                // Edge glow
                float edge = 1.0 - abs(i.uv.x * 2.0 - 1.0);
                edge *= 1.0 - abs(i.uv.y * 2.0 - 1.0);
                edge = pow(edge, _EdgeGlow);
                
                // Pulsing effect
                float pulse = sin(_Time.y * 3.0) * 0.1 + 0.9;
                
                // Final color
                float3 finalColor = texColor.rgb * edge * pulse * 2.0;
                float alpha = texColor.a * edge * pulse;
                
                return float4(finalColor, alpha);
            }
            ENDCG
        }
    }
}
