#include "..\Lib\IncBuiltIn.hlsl"
#include "..\Lib\IncVertexFormats.hlsl"
#include "..\Lib\IncLights.hlsl"

/**********************************************************************************************************
BUFFERS & VARIABLES
**********************************************************************************************************/
cbuffer cbPerFrame : register(b0)
{
    PerFrame gPerFrame;
};

cbuffer cbHemispheric : register(b1)
{
    HemisphericLight gHemiLight;
};

cbuffer cbDirectionals : register(b2)
{
    uint gDirLightsCount;
    DirectionalLight gDirLights[MAX_LIGHTS_DIRECTIONAL];
};

cbuffer cbSpots : register(b3)
{
    uint gSpotLightsCount;
    SpotLight gSpotLights[MAX_LIGHTS_SPOT];
};

cbuffer cbPoints : register(b4)
{
    uint gPointLightsCount;
    PointLight gPointLights[MAX_LIGHTS_POINT];
};

cbuffer cbGlobal : register(b5)
{
    Globals gGlobal;
};

Texture2DArray<float> gShadowMapDir : register(t0);
Texture2DArray<float> gShadowMapSpot : register(t1);
TextureCubeArray<float> gShadowMapPoint : register(t2);
Texture2DArray gDiffuseMapArray : register(t3);
Texture2DArray gNormalMapArray : register(t4);
Texture2DArray gSpecularMapArray : register(t5);
Texture2DArray gMetallicMapArray : register(t6);
Texture2DArray gRoughnessMapArray : register(t7);

SamplerState SamplerDiffuse : register(s0);
SamplerState SamplerNormal : register(s1);

/**********************************************************************************************************
POSITION NORMAL TEXTURE
**********************************************************************************************************/
float4 main(PSVertexPositionNormalTextureTangent input) : SV_TARGET
{
    float4 diffuseColor = gDiffuseMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex));
	float3 normalMap = gNormalMapArray.Sample(SamplerNormal, float3(input.tex, input.textureIndex)).rgb;
	float3 normalWorld = NormalSampleToWorldSpace(normalMap, input.normalWorld, input.tangentWorld);

	ComputeLightsInput lInput;

	lInput.material = input.material;
	// The specular map acts as a scalar mask over the material specular color
	lInput.material.Specular *= gSpecularMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex)).r;
	// The metallic and roughness maps act as scalar masks over the material scalars
	lInput.material.Metallic *= gMetallicMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex)).r;
	lInput.material.Roughness *= gRoughnessMapArray.Sample(SamplerDiffuse, float3(input.tex, input.textureIndex)).r;
	lInput.objectPosition = input.positionWorld;
	lInput.objectNormal = normalWorld;
    lInput.objectDiffuseColor = diffuseColor * input.tintColor;

    lInput.eyePosition = gPerFrame.EyePosition;
    lInput.levelOfDetailRanges = gGlobal.LOD;

	lInput.hemiLight = gHemiLight;
    
    lInput.dirLightsCount = gDirLightsCount;
    lInput.dirLights = gDirLights;
	
    lInput.pointLightsCount = gPointLightsCount;
    lInput.pointLights = gPointLights;
	
    lInput.spotLightsCount = gSpotLightsCount;
    lInput.spotLights = gSpotLights;

	lInput.shadowMapDir = gShadowMapDir;
	lInput.shadowMapPoint = gShadowMapPoint;
	lInput.shadowMapSpot = gShadowMapSpot;
	lInput.minShadowIntensity = gGlobal.ShadowIntensity;

	lInput.fogStart = gGlobal.FogStart;
	lInput.fogRange = gGlobal.FogRange;
	lInput.fogColor = gGlobal.FogColor;

	return ComputeLights(lInput);
}
