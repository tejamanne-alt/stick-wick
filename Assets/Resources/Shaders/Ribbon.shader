// Maya's ribbon: red satin. The sets are unlit, so the ribbon carries its own soft light, from up and to the left of whoever
// is looking: folds turn dark, a sheen runs across the weave, the inside of a loop is duller. (In Resources: the ribbon is made
// at runtime and found by Resources.Load, so a build always has it.)
Shader "ProjectInk/Ribbon"
{
    Properties
    {
        _Color ("Red", Color) = (0.74, 0.05, 0.07, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Color;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 t : TEXCOORD1;
                float3 w : TEXCOORD2;
                float2 uv : TEXCOORD3;
                fixed4 c : COLOR;
            };

            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.t = UnityObjectToWorldDir(v.tangent.xyz);
                o.uv = v.texcoord.xy;
                o.c = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.w);
                float3 n = normalize(i.n);
                n = dot(n, v) < 0 ? -n : n;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float3 l = normalize(up * 0.75 - right * 0.45 + v * 0.6);
                float3 h = normalize(l + v);
                float3 t = normalize(i.t);
                float wrap = saturate(dot(n, l) * 0.6 + 0.4);
                float th = dot(t, h);
                float sheen = pow(sqrt(saturate(1 - th * th)), 22) * pow(saturate(dot(n, h)), 5);
                float rim = pow(1 - saturate(dot(n, v)), 3);
                fixed3 col = _Color.rgb * lerp(0.30, 1.12, wrap * wrap);
                col += fixed3(0.62, 0.26, 0.25) * sheen * 0.7 + fixed3(0.16, 0.03, 0.04) * rim;
                // the weave's fine ribs across it, gone before they can shimmer; the turned hem down each side
                float rib = i.uv.y * 260;
                col *= 1 + 0.07 * sin(rib) * saturate(1 - fwidth(rib) * 0.6);
                float e = min(i.uv.x, 1 - i.uv.x);
                col *= lerp(0.8, 1, smoothstep(0.045, 0.075, e)) * lerp(1.12, 1, smoothstep(0.0, 0.05, e));
                return fixed4(col * i.c.r, 1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}
