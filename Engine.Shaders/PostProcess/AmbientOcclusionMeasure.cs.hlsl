// Reduces the ambient occlusion map to the fraction of covered pixels that are noticeably occluded.
// Empty pixels (sky) are detected using the g-buffer world position map and excluded from the count.

// A covered pixel counts as occluded when its AO value falls below this
#define AO_DARK_THRESHOLD 0.75

Texture2D gAoMap : register(t0);
Texture2D gPositionMap : register(t1);
RWBuffer<float> gResult : register(u0);

groupshared float groupSum[1024];
groupshared float groupCount[1024];

// One group of 1024 threads keeps the reduction inside the group, so no interlocked writes across groups are needed
[numthreads(32, 32, 1)]
void main(uint3 groupThreadID : SV_GroupThreadID)
{
    uint width;
    uint height;
    gAoMap.GetDimensions(width, height);

    // Sample a bounded grid to keep the measurement cheap
    uint stepX = max(1u, width / 128u);
    uint stepY = max(1u, height / 128u);

    uint gridWidth = (width + stepX - 1u) / stepX;
    uint gridHeight = (height + stepY - 1u) / stepY;
    uint gridSamples = gridWidth * gridHeight;

    // Consecutive threads walk consecutive pixels
    uint lane = groupThreadID.y * 32u + groupThreadID.x;

    // Counting dark pixels instead of averaging the AO value keeps the signal robust: the plain average
    // is satisfied by a handful of fully black pixels over an otherwise white map, which looks terrible
    float darkSamples = 0.0;
    float coveredSamples = 0.0;

    for (uint sample = lane; sample < gridSamples; sample += 1024u)
    {
        int3 pixel = int3(int((sample % gridWidth) * stepX), int((sample / gridWidth) * stepY), 0);

        float4 position = gPositionMap.Load(pixel);

        // Empty pixels have zero world position
        if (dot(position.xyz, position.xyz) >= 1e-8)
        {
            float ao = gAoMap.Load(pixel).r;

            darkSamples += ao < AO_DARK_THRESHOLD ? 1.0 : 0.0;
            coveredSamples += 1.0;
        }
    }

    // Halving tree over the shared memory of the group
    groupSum[lane] = darkSamples;
    groupCount[lane] = coveredSamples;

    GroupMemoryBarrierWithGroupSync();

    [unroll]
    for (uint offset = 512u; offset > 0u; offset /= 2u)
    {
        if (lane < offset)
        {
            groupSum[lane] += groupSum[lane + offset];
            groupCount[lane] += groupCount[lane + offset];
        }

        GroupMemoryBarrierWithGroupSync();
    }

    if (lane == 0)
    {
        // No covered pixel means there is nothing to shade, reported as no occlusion
        gResult[0] = groupCount[0] > 0.0 ? groupSum[0] / groupCount[0] : 0.0;
    }
}