// Duotone print. The Custom shader slider controls the blend.
float3 Effect(float3 c, float2 uv, float seconds) {
    float y = smoothstep(.08,.95,lum(c));
    return lerp(float3(.04,.09,.20),float3(1,.79,.55),y);
}
