// Map brightness onto a moving indigo, coral and sunlight palette.
float3 Effect(float3 c, float2 uv, float seconds) {
    float v = saturate(lum(c) + .065*sin(seconds*2.8+5*uv.x));
    float3 a = lerp(float3(.025,.015,.09),float3(.21,.09,.74),smoothstep(0,.25,v));
    a = lerp(a,float3(1,.075,.33),smoothstep(.23,.49,v));
    a = lerp(a,float3(1,.65,.04),smoothstep(.46,.73,v));
    return lerp(a,float3(1,.99,.77),smoothstep(.72,.96,v));
}
