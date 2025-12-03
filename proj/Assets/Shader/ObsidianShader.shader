Shader "Custom/ObsidianPortal"
{
    Properties
    {
        _Color ("Base Color", Color) = (0.1, 0.1, 0.1, 1)
        _SpecColor ("Specular Color", Color) = (1, 1, 1, 1)
        _Shininess ("Shininess", Range(0.0, 1.0)) = 0.5
        _CrackNoise ("Crack Noise", 2D) = "white" { }
        _GlowColor ("Glow Color", Color) = (1, 0, 1, 1) // Magenta color for cracks
        _EmissionStrength ("Emission Strength", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // Shader properties
            float4 _Color;
            float4 _SpecColor;
            float _Shininess;
            sampler2D _CrackNoise; // Crack texture to simulate cracks or veins
            float4 _GlowColor; // Glow color (magenta)
            float _EmissionStrength; // Strength of the glow

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : POSITION;
                float3 normal : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            // Normal calculation, using the provided normal map or just finite differencing
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = v.normal;
                o.uv = v.vertex.xy * 0.1; // Scale the UVs for crack texture (for simulation)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                // Simulating light direction based on _WorldSpaceLightPos0
                float3 lightDir = normalize(_WorldSpaceLightPos0 - i.pos.xyz);
                float3 norm = normalize(i.normal);
                float NdotL = max(0.0, dot(norm, lightDir));

                // Blinn-Phong Lighting Model
                float3 halfVec = normalize(lightDir + float3(0, 1, 0)); // light from above
                float NdotH = max(0.0, dot(norm, halfVec));
                float specular = pow(NdotH, 16.0);

                // Crack texture for the surface detail (using noise)
                float crackDetail = tex2D(_CrackNoise, i.uv).r; // Grab crack detail based on UVs

                // Adding magenta color to the crack detail
                half3 crackColor = _GlowColor.rgb * crackDetail * _EmissionStrength; // Magenta glow effect

                // Adding subtle purple tint to the base color of obsidian
                half3 baseColor = _Color.rgb;
                baseColor = lerp(baseColor, half3(0.1, 0.05, 0.1), 0.2); // Adding purple hue

                // Final color with specular highlights
                half3 color = baseColor * (0.5 + 0.5 * NdotL) + _SpecColor.rgb * specular;
                
                // Add the glowing crack color on top of the base color
                color += crackColor;

                return half4(color, 1.0);
            }
            ENDCG
        }
    }
    // Use emission to make cracks glow
    FallBack "Diffuse"
}
