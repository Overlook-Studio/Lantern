// Subtle moving light leak at the edge of the film.
float3 Effect(float3 c, float2 uv, float seconds) {
    float flare=exp(-6*uv.x)*(.6+.35*sin(seconds*.9+uv.y*4));
    return c+(1-c)*float3(1,.29,.06)*flare;
}
