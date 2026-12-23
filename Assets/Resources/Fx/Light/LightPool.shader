// Where a torch's or a car's light lands on the ground: laid flat on it (LightBeam.cs), it brightens what is painted
// there (the sets are baked, so no Unity light touches them), so the stones and the road's own marks come up in it, and
// adds a little sheen of its own. One lamp or two.
Shader "ProjectInk/LightPool"
{
    Properties
    {
        _Color ("Light", Color) = (1, 1, 1, 1)
        _Lift ("How far it brightens the ground", Float) = 1
        _Sheen ("Its own sheen", Float) = 0.1
        _Lamp0 ("Lamp (pool space), w: strength", Vector) = (0, 1, 0, 1)
        _Lamp1 ("Second lamp, w: strength", Vector) = (0, 1, 0, 0)
        _Ahead ("The way it shines (pool space)", Vector) = (0, 0, 1, 0)
        _Spread ("Tan half angles across, up; length; hot spot", Vector) = (0.45, 0.45, 6, 7)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Cull Off
        ZWrite Off
        Offset -2, -2

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "LightBeam.cginc"
        float4 _Color, _Lamp0, _Lamp1, _Ahead, _Spread;
        float _Lift, _Sheen;

        struct v2f
        {
            float4 pos : SV_POSITION;
            float3 at : TEXCOORD0;
            nointerpolation float above : TEXCOORD1;
        };

        v2f vert (appdata_base v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.at = v.vertex.xyz;
            // (the wet floor's mirror camera looks from under the ground: it doesn't see the light lying on it)
            float3 eyeW = -mul(transpose((float3x3)UNITY_MATRIX_V), float3(UNITY_MATRIX_V._m03, UNITY_MATRIX_V._m13, UNITY_MATRIX_V._m23));
            o.above = mul(unity_WorldToObject, float4(eyeW, 1.0)).y > 0.0 ? 1.0 : 0.0;
            return o;
        }

        float Lamp(float3 at, float4 lamp)
        {
            float3 f = normalize(_Ahead.xyz), d = at - lamp.xyz;
            float3 r = abs(f.y) > 0.99 ? float3(1.0, 0.0, 0.0) : normalize(cross(float3(0.0, 1.0, 0.0), f));
            float3 u = cross(f, r);
            float3 p = float3(dot(d, r), dot(d, u), dot(d, f));
            return lamp.w * PoolLight(p, float3(r.y, u.y, f.y), _Spread.xy, _Spread.z, _Spread.w);
        }

        float Light(v2f i) { return i.above * (Lamp(i.at, _Lamp0) + (_Lamp1.w > 0.0 ? Lamp(i.at, _Lamp1) : 0.0)); }
        ENDCG

        Pass
        {
            Blend DstColor One                  // the ground's own picture, brighter
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag (v2f i) : SV_Target { return float4(_Color.rgb * LightShoulder(Light(i) * _Lift), 1.0); }
            ENDCG
        }
        Pass
        {
            Blend OneMinusDstColor One          // and the light on its wet skin
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag (v2f i) : SV_Target
            {
                float l = Light(i);
                if (l <= 0.0) return 0.0;
                return float4(max(_Color.rgb * LightShoulder(l * _Sheen) + LightDither(i.pos.xy), 0.0), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
