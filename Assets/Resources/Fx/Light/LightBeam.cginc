// The light of a torch or a headlamp, worked out rather than painted: shared by LightBeam.shader (the light hanging
// in the damp air) and LightPool.shader (where it lands on the ground). Lamp space: the lens at the origin, the light
// going out along +z. Plain maths only (no Unity calls), so tools/light_preview.js can run this same file.
#ifndef INK_LIGHT_BEAM
#define INK_LIGHT_BEAM

#define BEAM_STEPS 8

// Across the beam: q2 is the squared distance from its axis, 1 at its rim. A bright middle, melting into a wide weak
// spill that reaches nothing at the rim with no edge to see.
float BeamAcross(float q2, float hot)
{
    float rim = saturate(1.0 - q2);
    return rim * rim * (0.30 + 0.70 * exp(-hot * q2));
}

// Along the beam: it dies away to nothing by its end.
float BeamAlong(float z, float len)
{
    float f = saturate(1.0 - z / len);
    return f * f * (3.0 - 2.0 * f);
}

// The light scattered to the eye along the ray ro + t * rd (rd of length 1). shape: x how far behind the lens the cone's
// tip lies, y the tangent of its half angle, z its length, w the hot spot's tightness. ground: a plane (n, d) in lamp
// space, nothing below it. tSeen: how far along the ray the face being drawn is (its far face is dropped, so each
// pixel is lit once); negative: the eye is in the beam, keep it.
float BeamScatter(float3 ro, float3 rd, float4 shape, float4 ground, float tSeen)
{
    float a = shape.x, k = shape.y, len = shape.z;
    float t0 = 0.0, t1 = 1e5;
    // between the lens and the end
    float dz = abs(rd.z) < 1e-5 ? 1e-5 : rd.z;
    float s0 = -ro.z / dz, s1 = (len - ro.z) / dz;
    t0 = max(t0, min(s0, s1));
    t1 = min(t1, max(s0, s1));
    // above the ground
    float gn = dot(ground.xyz, rd), gd = dot(ground.xyz, ro) + ground.w;
    if (abs(gn) < 1e-6) { if (gd < 0.0) return 0.0; }
    else if (gn > 0.0) t0 = max(t0, -gd / gn);
    else t1 = min(t1, -gd / gn);
    // in the cone (of its two halves, the one in front of the tip)
    float zo = ro.z + a, k2 = k * k;
    float A = dot(rd.xy, rd.xy) - k2 * dz * dz;
    float B = dot(ro.xy, rd.xy) - k2 * zo * dz;
    float C = dot(ro.xy, ro.xy) - k2 * zo * zo;
    if (abs(A) < 1e-6) A = 1e-6;
    float disc = B * B - A * C;
    if (A > 0.0)
    {
        if (disc <= 0.0) return 0.0;
        float r = sqrt(disc);
        t0 = max(t0, (-B - r) / A);
        t1 = min(t1, (-B + r) / A);
    }
    else
    {
        float r = sqrt(max(disc, 0.0));
        if (dz > 0.0) t0 = max(t0, (-B - r) / A);
        else t1 = min(t1, (-B + r) / A);
    }
    if (t1 <= t0) return 0.0;
    if (tSeen >= 0.0 && tSeen > 0.5 * (t0 + t1)) return 0.0;
    // Steps of equal angle seen from the cone's tip: the light falls off with the square of the distance from there,
    // and this takes that out exactly, so a few steps are smooth even looking straight into the lamp.
    float3 toTip = float3(0.0, 0.0, -a) - ro;
    float tc = dot(toTip, rd);
    float D = max(length(ro + rd * tc - float3(0.0, 0.0, -a)), 0.02);
    float th0 = atan((t0 - tc) / D), th1 = atan((t1 - tc) / D);
    float sum = 0.0;
    for (int i = 0; i < BEAM_STEPS; i++)
    {
        float th = lerp(th0, th1, (float(i) + 0.5) / float(BEAM_STEPS));
        float3 p = ro + rd * (tc + D * tan(th));
        float w = k * max(p.z + a, 1e-3);
        sum += BeamAcross(dot(p.xy, p.xy) / (w * w), shape.w) * BeamAlong(max(p.z, 0.0), len);
    }
    return sum / float(BEAM_STEPS) * (th1 - th0) / D;
}

// The light landing at p (from the lamp; axes: right, up, ahead) on ground facing n. spread: the tangents of its half
// angles across and up.
float PoolLight(float3 p, float3 n, float2 spread, float len, float hot)
{
    if (p.z <= 0.0) return 0.0;
    float2 q = p.xy / (spread * p.z);
    float d2 = dot(p, p);
    float facing = saturate(dot(-p, n) / sqrt(d2));
    // (softened near the lamp, and thrown to suit its reach, as its reflector does; rough wet ground catches a low
    // light far better than a smooth one would)
    return BeamAcross(dot(q, q), hot) * BeamAlong(p.z, len) * sqrt(facing) / (0.6 + d2 * 5.0 / (len * len));
}

// A film-like shoulder: bright light eases up to white, never clips to a flat patch.
float LightShoulder(float x) { return 1.0 - exp(-x); }

// Under one grey step of fine noise, so a long soft fade in the dark doesn't show in bands.
float LightDither(float2 px) { return (frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))) - 0.5) / 255.0; }

#endif
