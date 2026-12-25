// A small solid thing whose light is painted on it, point by point (the velvet pouch, the ring on his finger: StoryBank.Shaded).
// In Resources: what wears it is made at runtime, so a build always has it.
Shader "ProjectInk/Painted"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f { float4 pos : SV_POSITION; fixed4 c : COLOR; };

            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.c = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target { return fixed4(i.c.rgb, 1); }
            ENDCG
        }
    }
}
