float3 Effect(float3 c, float2 uv, float seconds) {
    float edge=abs(lum(readScreen(uv+stepUV))-lum(readScreen(uv-stepUV)));
    return floor(saturate(c)*6+.5)/6*(1-smoothstep(.07,.4,edge));
}
