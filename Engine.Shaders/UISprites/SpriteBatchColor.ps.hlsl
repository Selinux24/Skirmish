#include "..\Lib\IncSprites.hlsl"

/**********************************************************************************************************
SPRITE BATCH COLOR
**********************************************************************************************************/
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
float4 main(PSSpriteBatchColor input) : SV_TARGET
{
    return saturate(input.color * input.tintColor);
}