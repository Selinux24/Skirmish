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
struct VSSpriteBatchColor
{
    float3 positionLocal : POSITION;
    float4 color : COLOR0;
    row_major float4x4 localTransform : LOCALTRANSFORM;
    float4 tintColor : TINTCOLOR;
};

struct PSSpriteBatchColor
{
    float4 positionHomogeneous : SV_POSITION;
    float3 positionWorld : POSITION;
    float4 color : COLOR0;
    float4 tintColor : TINTCOLOR;
};

/**********************************************************************************************************
SPRITE BATCH COLOR
**********************************************************************************************************/
PSSpriteBatchColor main(VSSpriteBatchColor input)
{
    PSSpriteBatchColor output = (PSSpriteBatchColor) 0;

    float4x4 wvp = mul(input.localTransform, gPerFrame.OrthoViewProjection);

    output.positionHomogeneous = mul(float4(input.positionLocal, 1), wvp);
    output.positionWorld = output.positionHomogeneous.xyz;
    output.color = input.color;
    output.tintColor = input.tintColor;

    return output;
}