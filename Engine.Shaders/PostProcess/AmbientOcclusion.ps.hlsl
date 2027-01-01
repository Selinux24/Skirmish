#include "..\Lib\IncHelpers.hlsl"
#include "..\Lib\IncBuiltIn.hlsl"

cbuffer cbPerFrame : register(b0) { PerFrame gPerFrame; }

cbuffer cbPerPass : register(b1)
{
    // Ambient occlusion radius in world units
    float gRadius;
    // Depth comparison bias
    float gBias;
    // AO curve power
    float gPower;
    // Unused in this pass
    float gIntensity;
}

// G-buffer world position (xyz) and world normal (xyz)
Texture2D gPositionMap : register(t0);
Texture2D gNormalMap : register(t1);

SamplerState SamplerPoint : register(s0)
{
    Filter = MIN_MAG_MIP_POINT;
    AddressU = CLAMP;
    AddressV = CLAMP;
};

#define AO_SAMPLE_COUNT 12
// Occluders farther in front than this (in radii) are ignored to avoid halos
#define AO_MAX_RANGE_SCALE 2.5

struct PSVertexEmpty
{
    float4 hpos : SV_Position;
    float2 uv : TEXCOORD0;
};

float4 main(PSVertexEmpty input) : SV_TARGET
{
    float4 positionData = gPositionMap.Sample(SamplerPoint, input.uv);
    float4 normalData = gNormalMap.Sample(SamplerPoint, input.uv);

    float3 position = positionData.xyz;
    float3 normal = normalData.xyz;

    // Empty g-buffer pixel (no geometry): no occlusion
    if (dot(position, position) < 1e-8 || dot(normal, normal) < 1e-8)
    {
        return float4(1.0, 1.0, 1.0, 1.0);
    }

    normal = normalize(normal);

    // Build an orthonormal tangent frame around the normal
    float3 up = abs(normal.y) < 0.999 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    float3 tangent = normalize(cross(up, normal));
    float3 bitangent = cross(normal, tangent);

    // Per-pixel pseudo-random value to rotate the sampling kernel.
    // Derived from world position so the pattern is anchored to the surface and does not shift when the camera moves.
    float rotation = Hash(position) * TWO_PI;

    float occlusion = 0.0;
    float validSamples = 0.0;

    [unroll]
    for (int i = 0; i < AO_SAMPLE_COUNT; i++)
    {
        float fi = i + 0.5;

        // Stratified sample over the unit hemisphere projected onto its disc
        float r = sqrt(fi / AO_SAMPLE_COUNT);
        float angle = fi * GOLDEN_ANGLE + rotation;
        float3 localDir = float3(r * cos(angle), r * sin(angle), sqrt(max(0.0, 1.0 - r * r)));

        // Hemisphere direction with the z component aligned to the surface normal
        float3 dir = normalize(tangent * localDir.x + bitangent * localDir.y + normal * localDir.z);

        float3 samplePosition = position + dir * gRadius;

        float4 clip = mul(float4(samplePosition, 1.0), gPerFrame.ViewProjection);
        if (clip.w <= 0.0)
        {
            continue;
        }

        float2 suv = (clip.xy / clip.w) * float2(0.5, -0.5) + 0.5;
        if (suv.x < 0.0 || suv.x > 1.0 || suv.y < 0.0 || suv.y > 1.0)
        {
            continue;
        }

        validSamples += 1.0;

        float3 scenePosition = gPositionMap.Sample(SamplerPoint, suv).xyz;
        // Sky / empty pixel: this direction is open, no occlusion
        if (dot(scenePosition, scenePosition) < 1e-8)
        {
            continue;
        }

        // Measure occlusion along the actual line of sight (the ray from the eye through the sample)
        // instead of by radial distance. Radial distance over-counts occluders at grazing view angles,
        // which made surfaces flip between fully occluded and fully open as the camera orbited.
        float3 toSample = samplePosition - gPerFrame.EyePosition;
        float sampleDistance = length(toSample);
        float3 rayDirection = toSample / sampleDistance;

        float3 toScene = scenePosition - gPerFrame.EyePosition;
        float sceneDepth = dot(toScene, rayDirection);

        // Positive when the visible surface is in front of the sample point along the ray
        float depthDifference = sampleDistance - sceneDepth;

        // Count occlusion only within the bias and range window to avoid self-occlusion and halos
        float range = gRadius * AO_MAX_RANGE_SCALE;
        if (depthDifference > gBias && depthDifference < range)
        {
            // Linear falloff across the window: an occluder just past the bias darkens the sample fully,
            // while one near the end of the range fades out. Counting every hit as 1.0 saturated large
            // regions to fully black, which read as exaggerated dark blobs.
            occlusion += 1.0 - (depthDifference - gBias) / max(range - gBias, 1e-4);
        }
    }

    float ao = validSamples > 0.0 ? saturate(1.0 - occlusion / validSamples) : 1.0;
    ao = pow(ao, gPower);

    return float4(ao, ao, ao, 1.0);
}