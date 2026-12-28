// Two offset ink screens on warm paper.
float dotPlate(float2 p, float density, float angle) {
    float2 axis = float2(cos(angle),sin(angle));
    float2 cell = frac(float2(dot(axis,p),dot(float2(-axis.y,axis.x),p)))-.5;
    float radius = .69 * pow(saturate(density),.67);
    return 1-smoothstep(radius-.075,radius+.075,length(cell));
}
float3 Effect(float3 c, float2 uv, float seconds) {
    float2 p = uv * float2(stepUV.y/stepUV.x,1)*112;
    float red = dotPlate(p,1-c.b,.36);
    float blue = dotPlate(p+float2(.46,0),1-c.r,-.42);
    float3 paper = float3(1,.926,.766);
    paper *= lerp(float3(1,1,1),float3(1,.32,.24),red);
    return paper * lerp(float3(1,1,1),float3(.08,.36,.53),blue);
}
