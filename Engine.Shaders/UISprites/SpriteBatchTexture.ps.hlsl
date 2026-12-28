#include "..\Lib\IncSprites.hlsl"

/**********************************************************************************************************
SPRITE BATCH TEXTURE
**********************************************************************************************************/
struct PSSpriteBatchTexture
{
    float4 positionHomogeneous : SV_POSITION;
    float3 positionWorld : POSITION;
    float2 tex : TEXCOORD0;
    float4 tintColor : TINTCOLOR;
    uint textureIndex : TEXTUREINDEX;
};

Texture2DArray gTextureArray : register(t0);

SamplerState SamplerLinear : register(s0)
{
    Filter = MIN_MAG_MIP_LINEAR;
    AddressU = WRAP;
    AddressV = WRAP;
};

/**********************************************************************************************************
SPRITE BATCH TEXTURE
**********************************************************************************************************/
float4 main(PSSpriteBatchTexture input) : SV_TARGET
{
    float4 color = gTextureArray.Sample(SamplerLinear, float3(input.tex, input.textureIndex));

    return saturate(color * input.tintColor);
}