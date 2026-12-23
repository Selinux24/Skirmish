// Reduces the ambient occlusion map to a single coverage-weighted average occlusion value.
// Empty pixels (sky) are detected using the g-buffer world position map and excluded from the average.

Texture2D gAoMap : register(t0);
Texture2D gPositionMap : register(t1);
RWBuffer<float> gResult : register(u0);

[numthreads(1, 1, 1)]
void main(uint3 dispatchThreadID : SV_DispatchThreadID)
{
    uint width;
    uint height;
    gAoMap.GetDimensions(width, height);

    // Sample a bounded grid to keep the measurement cheap
    uint stepX = max(1u, width / 128u);
    uint stepY = max(1u, height / 128u);

    float occlusionSum = 0.0;
    float coveredSamples = 0.0;

    for (uint y = 0; y < height; y += stepY)
    {
        for (uint x = 0; x < width; x += stepX)
        {
            int3 pixel = int3(int(x), int(y), 0);

            float4 position = gPositionMap.Load(pixel);

            // Empty pixels have zero world position
            if (dot(position.xyz, position.xyz) >= 1e-8)
            {
                occlusionSum += gAoMap.Load(pixel).r;
                coveredSamples += 1.0;
            }
        }
    }

    gResult[0] = coveredSamples > 0.0 ? occlusionSum / coveredSamples : 1.0;
}