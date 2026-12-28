// Three wavelengths refract through a moving glass ring.
float3 Effect(float3 c, float2 uv, float seconds) {
    float2 p = (uv - .5) * float2(stepUV.y / stepUV.x, 1);
    float d = length(p);
    float r = frac(seconds * .34) * 1.45 - .18;
    float ring = exp(-45 * (d-r) * (d-r));
    float ripple = sin(35 * (d-r)) * ring;
    float2 dir = (uv-.5) / max(d, .001);
    float2 q = uv - dir * (.066 * ripple);
    float2 shift = dir * .022 * ring;
    float3 glass = float3(readScreen(q+shift).r, readScreen(q).g, readScreen(q-shift).b);
    return lerp(c, glass, saturate(3*ring)) + ring * float3(.05,.09,.12);
}
