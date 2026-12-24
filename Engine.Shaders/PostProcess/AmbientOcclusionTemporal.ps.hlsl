cbuffer cbPerPassTemporal : register(b0)
{
    // View-projection matrix of the previous frame, used to reproject the accumulated history
    float4x4 gPreviousViewProjection;
    // 1 when there is a valid history to blend, 0 on the first frame / after a resize
    float gHistoryValid;
    float2 PAD0;
};

// Current-frame ambient occlusion, previous accumulated history, and g-buffer world position
Texture2D gCurrentAoMap : register(t0);
Texture2D gHistoryAoMap : register(t1);
Texture2D gPositionMap : register(t2);

SamplerState SamplerPoint : register(s0)
{
    Filter = MIN_MAG_MIP_POINT;
    AddressU = CLAMP;
    AddressV = CLAMP;
};

// Fraction of the current sample kept each frame (lower = smoother, more history weight)
#define AO_TEMPORAL_WEIGHT 0.15

struct PSVertexEmpty
{
    float4 hpos : SV_Position;
    float2 uv : TEXCOORD0;
};

float4 main(PSVertexEmpty input) : SV_TARGET
{
    float2 uv = input.uv;
    float currentAo = gCurrentAoMap.Sample(SamplerPoint, uv).r;

    float ao = currentAo;

    if (gHistoryValid > 0.5)
    {
        float3 position = gPositionMap.Sample(SamplerPoint, uv).xyz;

        if (dot(position, position) > 1e-8)
        {
            float4 clip = mul(float4(position, 1.0), gPreviousViewProjection);
            if (clip.w > 0.0)
            {
                float2 prevUv = (clip.xy / clip.w) * float2(0.5, -0.5) + 0.5;
                if (prevUv.x >= 0.0 && prevUv.x <= 1.0 && prevUv.y >= 0.0 && prevUv.y <= 1.0)
                {
                    float historyAo = gHistoryAoMap.Sample(SamplerPoint, prevUv).r;
                    ao = lerp(historyAo, currentAo, AO_TEMPORAL_WEIGHT);
                }
            }
        }
    }

    return float4(ao, ao, ao, 1.0);
}