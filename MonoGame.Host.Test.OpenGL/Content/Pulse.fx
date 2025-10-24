// ===== Platform glue (same as before) =====
#ifdef OPENGL
    #define SV_Target COLOR
    #define VS_SHADERMODEL vs_3_0
    #define PS_SHADERMODEL ps_3_0
#else
    #define VS_SHADERMODEL vs_4_0
    #define PS_SHADERMODEL ps_4_0
#endif

// ===== Parameters =====
float4x4 World;
float4x4 View;
float4x4 Projection;

// NEW: how far to “lift” the glow off the tube surface (world units)
float Expand = 0.0;

float3 GlowColor      = float3(0.3, 0.9, 1.0);
float  GlowIntensity  = 3.5;
float  TimeSec        = 0.0;
float  Speed          = 0.6;
float  PulseWidth     = 0.08;
float  Softness       = 0.02;
int    PulseCount     = 1;
float  PulseOffset[4];

// ===== IO structs =====
struct VSIn {
    float3 Position : POSITION0;
    float3 Normal   : NORMAL0;    // <-- use this to inflate
    float2 TexCoord : TEXCOORD0;
};

struct VSOut {
    float4 Position : POSITION0;
    float2 UV       : TEXCOORD0;
};

float3x3 WorldToNormalMatrix(float4x4 m)
{
    // upper-left 3x3 inverse-transpose (assuming no projective terms)
    float3x3 a = (float3x3)m;
    // For most game uses, inverse-transpose can be skipped if World is rigid.
    // Keep it simple & stable:
    return a;
}

VSOut VSMain(VSIn input)
{
    VSOut o;

    // Transform normal into world-space and normalize
    float3 nWorld = normalize(mul(input.Normal, WorldToNormalMatrix(World)));

    // World position, inflated along the world normal
    float3 pWorld = mul(float4(input.Position, 1.0), World).xyz + nWorld * Expand;

    float4 vp = mul(float4(pWorld, 1.0), View);
    o.Position = mul(vp, Projection);
    o.UV = input.TexCoord;
    return o;
}

// --- rest of shader (unchanged) ---
float smoothBand(float x, float center, float width, float softness)
{
    float halfW = width * 0.5;
    float a = smoothstep(center - halfW - softness, center - halfW + softness, x);
    float b = 1.0 - smoothstep(center + halfW - softness, center + halfW + softness, x);
    return saturate(a * b);
}

float4 PSMain(VSOut input) : SV_Target
{
    float u = input.UV.x;
    float v = input.UV.y;

    float glow = 0.0;
    int count = max(PulseCount, 1);
    [unroll] for (int i = 0; i < 4; i++)
    {
        if (i >= count) break;
        float center = frac(PulseOffset[i] + TimeSec * Speed);
        glow += smoothBand(u,      center, PulseWidth, Softness);
        glow += smoothBand(u + 1., center, PulseWidth, Softness);
    }

    float across = smoothstep(0.05, 0.25, v) * (1.0 - smoothstep(0.75, 0.95, v));
    float emissive = glow * across * GlowIntensity;
    return float4(GlowColor * emissive, 1.0);
}

technique EmissivePulse
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL VSMain();
        PixelShader  = compile PS_SHADERMODEL PSMain();
    }
}
