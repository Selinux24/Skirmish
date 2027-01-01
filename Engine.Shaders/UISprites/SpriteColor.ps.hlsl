#include "..\Lib\IncSprites.hlsl"

/**********************************************************************************************************
BUFFERS & VARIABLES
**********************************************************************************************************/
cbuffer cbGlobal : register(b0)
{
    Globals gGlobal;
};

cbuffer cbPerSprite : register(b1)
{
    float4x4 gLocal;
    float4 gSize;
    float4 gColor1;
    float4 gColor2;
    float4 gColor3;
    float4 gColor4;
    bool gUsePct;
    float3 gPct;
    uint gDirection;
    uint gChannel;
    uint gTextureIndex;
    bool gUseRect;
    float4 gRectangle;
};

/**********************************************************************************************************
SPRITE COLOR
**********************************************************************************************************/
float4 main(PSSpriteColor input) : SV_TARGET
{
    float4 color = input.color;
    if (gUsePct)
    {
        float pct = gDirection == 0 ? MapScreenCoordX(input.positionWorld.x, gSize, gGlobal.ScreenResolution) : MapScreenCoordY(input.positionWorld.y, gSize, gGlobal.ScreenResolution);
        float4 tintColor = GetTintColor(pct, gPct, gColor1, gColor2, gColor3, gColor4);
 
        color = saturate(color * tintColor);
    }
    else 
    {
        color = saturate(color * gColor1);
    }
    
    color = GetChannel(color, gChannel);

    if (gUseRect)
    {
        return EvaluateRect(input.positionWorld.xy, color, gGlobal.ScreenResolution, gRectangle);
    }
    
    return color;
}
