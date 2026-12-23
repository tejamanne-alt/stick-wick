// The light of a torch or a headlamp hanging in the damp night air: a true soft volume (LightBeam.cs makes its hull).
// No edges and no crossed cards, the same from every side and with the eye inside it. It stops at the ground.
Shader "ProjectInk/LightBeam"
{
    Properties
    {
        _Color ("Light", Color) = (1, 1, 1, 1)
        _Power ("Strength", Float) = 0.1
        _Shape ("Tip behind the lens, tan half angle, length, hot spot", Vector) = (0.05, 0.45, 6, 7)
        _Ground ("The ground, in lamp space (normal, d)", Vector) = (0, 0, 0, 1)
        _Level ("Or level ground in the world, for a lamp that turns (x: its height, w: 1 to use it)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Cull Off
        ZWrite Off
        Blend OneMinusDstColor One          // (screen: two beams crossing brighten each other and never burn out)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "LightBeam.cginc"

            float4 _Color, _Shape, _Ground, _Level;
            float _Power;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 ray : TEXCOORD0;                  // from the eye, lamp space
                nointerpolation float4 eye : TEXCOORD1;  // the eye, lamp space; w: 1 when it is in the beam
                nointerpolation float4 ground : TEXCOORD2;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                // the eye out of the view matrix itself: right for the wet floor's mirror camera too
                float3 eyeW = -mul(transpose((float3x3)UNITY_MATRIX_V), float3(UNITY_MATRIX_V._m03, UNITY_MATRIX_V._m13, UNITY_MATRIX_V._m23));
                float3 eye = mul(unity_WorldToObject, float4(eyeW, 1.0)).xyz;
                bool inside = eye.z > -0.3 && eye.z < _Shape.z + 0.3
                              && length(eye.xy) < _Shape.y * (max(eye.z, 0.0) + _Shape.x) * 1.08 + 0.3;
                o.eye = float4(eye, inside ? 1.0 : 0.0);
                o.ground = _Level.w > 0.5 ? mul(float4(0.0, 1.0, 0.0, -_Level.x), unity_ObjectToWorld) : _Ground;
                if (!inside)
                {
                    o.pos = UnityObjectToClipPos(v.vertex);
                    o.ray = v.vertex.xyz - eye;
                    return o;
                }
                // in the beam there is no front face to draw: the end cap (its uv is a disc bigger than the screen) is
                // laid over the whole view, and the rest of the hull folded away
                bool cap = v.normal.z > 0.5;
                o.pos = cap ? float4(v.texcoord.xy, UNITY_NEAR_CLIP_VALUE, 1.0) : float4(2.0, 2.0, 2.0, 1.0);
                float3 rv = float3((v.texcoord.x + UNITY_MATRIX_P._m02) / UNITY_MATRIX_P._m00,
                                   (v.texcoord.y + UNITY_MATRIX_P._m12) / UNITY_MATRIX_P._m11, -1.0);
                o.ray = mul((float3x3)unity_WorldToObject, mul(transpose((float3x3)UNITY_MATRIX_V), rv));
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float seen = length(i.ray);
                float s = BeamScatter(i.eye.xyz, i.ray / seen, _Shape, i.ground, i.eye.w > 0.5 ? -1.0 : seen);
                if (s <= 0.0) return 0.0;
                return float4(max(_Color.rgb * LightShoulder(s * _Power) + LightDither(i.pos.xy), 0.0), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
