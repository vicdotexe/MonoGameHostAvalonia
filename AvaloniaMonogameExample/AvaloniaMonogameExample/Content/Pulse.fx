// ===== Platform profile glue =====
#ifdef OPENGL
    // MonoGame sets OPENGL when building for DesktopGL.
    #define SV_Target COLOR
    #define VS_SHADERMODEL vs_3_0
    #define PS_SHADERMODEL ps_3_0
#else
    // DirectX (WindowsDX). If you require Reach on very old GPUs, drop to 2_0.
    #define VS_SHADERMODEL vs_4_0
    #define PS_SHADERMODEL ps_4_0
#endif

// ===== Parameters =====
float4x4 World;
float4x4 View;
float4x4 Projection;

float3 GlowColor      = float3(0.3, 0.9, 1.0);
float  GlowIntensity  = 3.5;

float  TimeSec        = 0.0;
float  Speed          = 0.6;   // U units per second
float  PulseWidth     = 0.08;  // fraction of path length in U
float  Softness       = 0.02;  // edge falloff
int    PulseCount     = 1;
float  PulseOffset[4];         // up to 4 pulses (0..1)

// ===== IO structs (POSITION/TEXCOORD so it works on GL & DX) =====
struct VSIn {
    float3 Position : POSITION0;
    float2 TexCoord : TEXCOORD0; // x = U along path [0..1], y = V around tube [0..1]
};

struct VSOut {
    float4 Position : POSITION0;
    float2 UV       : TEXCOORD0;
};

// ===== Helpers =====
float smoothBand(float x, float center, float width, float softness)
{
    float halfW = width * 0.5;
    float left  = center - halfW;
    float right = center + halfW;

    float a = smoothstep(left - softness, left + softness, x);
    float b = 1.0 - smoothstep(right - softness, right + softness, x);
    return saturate(a * b);
}

// ===== Shaders =====
VSOut VSMain(VSIn input)
{
    VSOut o;
    float4 wp = mul(float4(input.Position, 1.0), World);
    float4 vp = mul(wp, View);
    o.Position = mul(vp, Projection);
    o.UV = input.TexCoord;
    return o;
}

float4 PSMain(VSOut input) : SV_Target
{
    float u = input.UV.x; // along path
    float v = input.UV.y; // around tube/ribbon 0..1

    float glow = 0.0;
    int count = max(PulseCount, 1);

    [unroll] for (int i = 0; i < 4; i++)
    {
        if (i >= count) break;
        float center = frac(PulseOffset[i] + TimeSec * Speed);

        // Evaluate twice to handle wrap near 0/1
        glow += smoothBand(u,      center, PulseWidth, Softness);
        glow += smoothBand(u + 1., center, PulseWidth, Softness);
    }

    // Optional across-width shaping so it looks more cylindrical
    float across = smoothstep(0.05, 0.25, v) * (1.0 - smoothstep(0.75, 0.95, v));

    float emissive = glow * across * GlowIntensity;
    return float4(GlowColor * emissive, 1.0);
}

// ===== Technique =====
technique EmissivePulse
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL VSMain();
        PixelShader  = compile PS_SHADERMODEL PSMain();
    }
}
