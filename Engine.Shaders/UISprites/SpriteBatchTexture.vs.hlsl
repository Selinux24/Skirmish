#include "..\Lib\IncSprites.hlsl"

/**********************************************************************************************************
BUFFERS & VARIABLES
**********************************************************************************************************/
cbuffer cbPerFrame : register(b0)
{
    PerFrame gPerFrame;
};

/**********************************************************************************************************
SPRITE BATCH INSTANCING
**********************************************************************************************************/
struct VSSpriteBatchTexture
{
    float3 positionLocal : POSITION;
    float2 tex : TEXCOORD0;
    row_major float4x4 localTransform : LOCALTRANSFORM;
    float4 tintColor : TINTCOLOR;
    uint textureIndex : TEXTUREINDEX;
};

struct PSSpriteBatchTexture
{
    float4 positionHomogeneous : SV_POSITION;
    float3 positionWorld : POSITION;
    float2 tex : TEXCOORD0;
    float4 tintColor : TINTCOLOR;
    uint textureIndex : TEXTUREINDEX;
};

/**********************************************************************************************************
SPRITE BATCH TEXTURE
**********************************************************************************************************/
PSSpriteBatchTexture main(VSSpriteBatchTexture input)
{
    PSSpriteBatchTexture output = (PSSpriteBatchTexture) 0;

    float4x4 wvp = mul(input.localTransform, gPerFrame.OrthoViewProjection);

    output.positionHomogeneous = mul(float4(input.positionLocal, 1), wvp);
    output.positionWorld = output.positionHomogeneous.xyz;
    output.tex = input.tex;
    output.tintColor = input.tintColor;
    output.textureIndex = input.textureIndex;

    return output;
}