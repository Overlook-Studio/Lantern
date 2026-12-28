// Twelve mirrored panes. Time drives a slow rotation and zoom.
float3 Effect(float3 c, float2 uv, float seconds) {
    float aspect = stepUV.y / stepUV.x;
    float2 p = (uv-.5) * float2(aspect,1);
    float d = length(p);
    float a = atan2(p.y, p.x+.000001) + seconds*.27;
    float s = 1.04719755;
    float fold = abs(frac(a/s+.5)-.5)*s;
    float spin = fold + .55*sin(seconds*.84);
    float2 q = float2(.28,.44) + float2(cos(spin)/aspect,sin(spin))*d*(.85+.28*cos(seconds));
    q = 1-abs(frac(q*.5)*2-1);
    float2 delta = (uv-.5)*.01;
    return float3(readScreen(q+delta).r,readScreen(q).g,readScreen(q-delta).b);
}
