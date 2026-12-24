#include "..\Lib\IncBuiltIn.hlsl"

cbuffer cbPerFrame : register(b0) { PerFrame gPerFrame; }

cbuffer cbPerPass : register(b1)
{
    float gRadius;
    float gBias;
    float gPower;
    // AO blend intensity
    float gIntensity;
}

Texture2D gDiffuseMap : register(t0);
Texture2D gAmbientOcclusionMap : register(t1);
Texture2D gEmissiveMap : register(t2);
Texture2D gPositionMap : register(t3); // G-buffer world position and normal, used to keep the blur from crossing edges
Texture2D gNormalMap : register(t4);

SamplerState SamplerLinear : register(s0)
{
    Filter = MIN_MAG_MIP_LINEAR;
    AddressU = CLAMP;
    AddressV = CLAMP;
};

SamplerState SamplerPoint : register(s1)
{
    Filter = MIN_MAG_MIP_POINT;
    AddressU = CLAMP;
    AddressV = CLAMP;
};

struct PSVertexEmpty
{
    float4 hpos : SV_Position;
    float2 uv : TEXCOORD0;
};

float4 main(PSVertexEmpty input) : SV_TARGET
{
    float4 color = gDiffuseMap.Sample(SamplerLinear, input.uv);

    float3 centerPosition = gPositionMap.Sample(SamplerPoint, input.uv).xyz;
    float3 centerNormal = normalize(gNormalMap.Sample(SamplerPoint, input.uv).xyz);

    // Bilateral blur: average the AO map weighting each tap by position and normal similarity,
    // so the smoothing stays within a surface and does not bleed across edges.
    float2 texel = 1.0 / gPerFrame.ScreenResolution;
    float sigma = max(gRadius * 0.5, 0.05);
    float ao = 0.0;
    float weightSum = 0.0;

    [unroll]
    for (int y = -2; y <= 2; y++)
    {
        [unroll]
        for (int x = -2; x <= 2; x++)
        {
            float2 uv = input.uv + float2(x, y) * texel;
            float3 position = gPositionMap.Sample(SamplerPoint, uv).xyz;
            float3 normal = normalize(gNormalMap.Sample(SamplerPoint, uv).xyz);

            float3 delta = position - centerPosition;
            float positionWeight = exp(-dot(delta, delta) / (sigma * sigma));
            float normalWeight = pow(saturate(dot(normal, centerNormal)), 4.0);
            float weight = positionWeight * normalWeight;

            ao += gAmbientOcclusionMap.Sample(SamplerLinear, uv).r * weight;
            weightSum += weight;
        }
    }

    ao = weightSum > 0.0 ? ao / weightSum : gAmbientOcclusionMap.Sample(SamplerLinear, input.uv).r;

    float aoBlend = lerp(1.0, ao, gIntensity);

    // Restore the emissive contribution so self-illuminated materials are not darkened by AO
    float3 emissive = gEmissiveMap.Sample(SamplerLinear, input.uv).rgb;

    return float4(color.rgb * aoBlend + emissive * (1.0 - aoBlend), color.a);
}