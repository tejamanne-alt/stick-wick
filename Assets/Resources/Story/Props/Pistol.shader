// Voss's pistol (tools/blender/build_pistol.py, VossPistol.cs): wet blued steel under a storm sky. The sets are baked and
// no Unity light reaches them, so its light is here: a cold key over the camera's shoulder, a rim from behind, the sky's
// reflection sliding along it as it turns, and the lightning. The texture's rgb is its colour (occlusion in it), its alpha
// the gloss. (The builder's preview, shade(), is this same sum: change both.)
Shader "ProjectInk/Pistol"
{
    Properties
    {
        _MainTex ("Colour, gloss in alpha", 2D) = "grey" {}
        _Flash ("Lightning", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Flash;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 n : TEXCOORD1;
                float3 at : TEXCOORD2;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.at = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv);
                float3 c = t.rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                float g = t.a;
                float3 N = normalize(i.n), V = normalize(_WorldSpaceCameraPos - i.at);
                float3 L1 = normalize(float3(-0.45, 0.75, -0.50)), L2 = normalize(float3(0.55, 0.50, 0.70));
                float p = 10.0 + 170.0 * g * g;
                float diff = 0.55 + 0.75 * saturate(dot(N, L1)) + 0.30 * saturate(dot(N, L2)) + _Flash * 1.2 * saturate(0.4 + 0.6 * N.y);
                float s1 = pow(max(1e-4, saturate(dot(N, normalize(L1 + V)))), p);
                float s2 = pow(max(1e-4, saturate(dot(N, normalize(L2 + V)))), p);
                float3 R = reflect(-V, N);
                float sky = 0.03 + 0.34 * smoothstep(-0.05, 0.75, R.y) + 0.42 * (1.0 - smoothstep(0.0, 0.16, abs(R.y - 0.18)));
                float fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                float env = sky * (1.0 + 2.0 * _Flash) * g * g;
                float3 col = c * diff + env * (c * 0.9 + 0.19 + 0.55 * fres) + g * g * (0.60 * s1 + 0.38 * s2) * (1.0 + 0.8 * _Flash);
                #ifdef UNITY_COLORSPACE_GAMMA
                col = LinearToGammaSpace(saturate(col));
                #endif
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Texture"
}
