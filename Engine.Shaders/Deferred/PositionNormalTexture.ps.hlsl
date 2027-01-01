#include "..\Lib\IncGBuffer.hlsl"

Texture2DArray gDiffuseMapArray : register(t0);
Texture2DArray gSpecularMapArray : register(t1);
Texture2DArray gMetallicMapArray : register(t2);
Texture2DArray gRoughnessMapArray : register(t3);

SamplerState SamplerDiffuse : register(s0);

struct PSVertex
{
    float4 positionHomogeneous : SV_POSITION;
    float3 positionWorld : POSITION;
    float3 normalWorld : NORMAL;
    float2 tex : TEXCOORD0;
    float4 tintColor : TINTCOLOR;
    uint textureIndex : TEXTUREINDEX;
    Material material;
};

/**********************************************************************************************************
POSITION TEXTURE
**********************************************************************************************************/
GBuffer main(PSVertex input)
{
    float4 diffuse = gDiffuseMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex));

    // The specular map acts as a scalar mask over the material specular color
    Material material = input.material;
    material.Specular *= gSpecularMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex)).r;
    // The metallic and roughness maps act as scalar masks over the material scalars
    material.Metallic *= gMetallicMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex)).r;
    material.Roughness *= gRoughnessMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex)).r;

    return Pack(input.positionWorld, normalize(input.normalWorld), diffuse * input.tintColor * input.material.Diffuse, true, material);
}
