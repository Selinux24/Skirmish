#ifndef __LIGHTS_INCLUDED__
#define __LIGHTS_INCLUDED__

#include "IncHelpers.hlsl"
#include "IncMaterials.hlsl"

#define MAX_LIGHTS_DIRECTIONAL          3
#define MAX_LIGHTS_DIRECTIONAL_CASCADES 3
#define MAX_LIGHTS_POINT                16
#define MAX_LIGHTS_SPOT                 16

#define SHADOW_SAMPLES_HD   16
#define SHADOW_SAMPLES_LD   4

#define MaxSampleCount      16

struct HemisphericLight
{
    float3 AmbientDown;
    float Pad1;
    float3 AmbientRange;
    float Pad2;
};
struct DirectionalLight
{
    float3 Diffuse;
    float Pad1;
    float3 Specular;
    float Pad2;
    float3 DirToLight;
    float CastShadow;
    float4 ToCascadeOffsetX;
    float4 ToCascadeOffsetY;
    float4 ToCascadeScale;
    float4x4 ToShadowSpace;
};
struct PointLight
{
    float3 Diffuse;
    float Pad1;
    float3 Specular;
    float Pad2;
    float3 Position;
    float Intensity;
    float Radius;
    float CastShadow;
    float2 PerspectiveValues;
    int MapIndex;
    uint Pad3;
    uint Pad4;
    uint Pad5;
};
struct SpotLight
{
    float3 Diffuse;
    float Pad1;
    float3 Specular;
    float Pad2;
    float3 Position;
    float Angle;
    float3 Direction;
    float Intensity;
    float Radius;
    float CastShadow;
    int MapIndex;
    uint MapCount;
    float4x4 FromLightVP;
};

SamplerComparisonState SamplerComparisonLessEqual : register(s10)
{
    Filter = COMPARISON_MIN_MAG_MIP_LINEAR;
    AddressU = BORDER;
    AddressV = BORDER;
    BorderColor = float4(1, 1, 1, 1);

    ComparisonFunc = LESS_EQUAL;
};
SamplerComparisonState PCFSampler : register(s11)
{
    Filter = COMPARISON_MIN_MAG_MIP_LINEAR;
    AddressU = CLAMP;
    AddressV = CLAMP;
    AddressW = CLAMP;
    MaxAnisotropy = 1;

    ComparisonFunc = LESS_EQUAL;
};

static float2 poissonDisk[MaxSampleCount] =
{
    float2(0.2770745f, 0.6951455f),
	float2(0.1874257f, -0.02561589f),
	float2(-0.3381929f, 0.8713168f),
	float2(0.5867746f, 0.1087471f),
	float2(-0.3078699f, 0.188545f),
	float2(0.7993396f, 0.4595091f),
	float2(-0.09242552f, 0.5260149f),
	float2(0.3657553f, -0.5329605f),
	float2(-0.3829718f, -0.2476171f),
	float2(-0.01085108f, -0.6966301f),
	float2(0.8404155f, -0.3543923f),
	float2(-0.5186161f, -0.7624033f),
	float2(-0.8135794f, 0.2328489f),
	float2(-0.784665f, -0.2434929f),
	float2(0.9920505f, 0.0855163f),
	float2(-0.687256f, 0.6711345f)
};

static float bias = 0.0001f;
static float poissonFactor = 3500.0f;

inline float CalcSpotShadowFactor(float3 pPosition, float minShadowIntensity, int mapIndex, float4x4 fromLightVP, Texture2DArray<float> shadowMap, uint samples)
{
    if (samples <= 0)
    {
        return 1.0f;
    }

    float4 lightPosition = mul(float4(pPosition, 1), fromLightVP);

    float2 tex = 0.0f;
    tex.x = (+lightPosition.x / lightPosition.w * 0.5f) + 0.5f;
    tex.y = (-lightPosition.y / lightPosition.w * 0.5f) + 0.5f;
    float z = (lightPosition.z / lightPosition.w) - bias;

    float sShadow = 0.0f;

    for (uint i = 0; i < samples; i++)
    {
        float3 stc = float3(tex + poissonDisk[i] / poissonFactor, mapIndex);

        sShadow += shadowMap.SampleCmpLevelZero(SamplerComparisonLessEqual, stc, z);
    }

    return max(minShadowIntensity, (sShadow / float(samples)));
}
inline float CalcPointShadowFactor(float3 lightToPixel, float minShadowIntensity, int mapIndex, float2 perspectiveValues, TextureCubeArray<float> shadowMapPoint)
{
	// Calc PCF depth
    float3 toPixelAbs = abs(lightToPixel);
    float z = max(toPixelAbs.x, max(toPixelAbs.y, toPixelAbs.z));
    float depth = (perspectiveValues.x * z + perspectiveValues.y) / z;

    return max(minShadowIntensity, shadowMapPoint.SampleCmpLevelZero(PCFSampler, float4(lightToPixel, mapIndex), depth));
}
inline float CalcCascadedShadowFactor(float3 pPosition, float minShadowIntensity, float4x4 toShadowSpace, float4 toCascadeOffsetX, float4 toCascadeOffsetY, float4 toCascadeScale, Texture2DArray<float> CascadeShadowMapTexture)
{
	// Transform the world position to shadow space
    float4 posShadowSpace = mul(float4(pPosition, 1.0), toShadowSpace);

	// Transform the shadow space position into each cascade position
    float4 posCascadeSpaceX = (toCascadeOffsetX + posShadowSpace.xxxx) * toCascadeScale;
    float4 posCascadeSpaceY = (toCascadeOffsetY + posShadowSpace.yyyy) * toCascadeScale;

	// Check which cascade we are in
    float4 inCascadeX = abs(posCascadeSpaceX) <= 1.0;
    float4 inCascadeY = abs(posCascadeSpaceY) <= 1.0;
    float4 inCascade = inCascadeX * inCascadeY;

	// Prepare a mask for the highest quality cascade the position is in
    float4 bestCascadeMask = inCascade;
    bestCascadeMask.yzw = (1.0 - bestCascadeMask.x) * bestCascadeMask.yzw;
    bestCascadeMask.zw = (1.0 - bestCascadeMask.y) * bestCascadeMask.zw;
    bestCascadeMask.w = (1.0 - bestCascadeMask.z) * bestCascadeMask.w;
    float bestCascade = dot(bestCascadeMask, float4(0.0, 1.0, 2.0, 3.0));
    if (bestCascade >= MAX_LIGHTS_DIRECTIONAL_CASCADES)
    {
		// Fully lit
        return 1.0;
    }

	// Pick the position in the selected cascade
    float3 UVD;
    UVD.x = dot(posCascadeSpaceX, bestCascadeMask);
    UVD.y = dot(posCascadeSpaceY, bestCascadeMask);
    UVD.z = posShadowSpace.z - bias;

	// Convert to shadow map UV values
    UVD.xy = 0.5 * UVD.xy + 0.5;
    UVD.y = 1.0 - UVD.y;

	// Compute the hardware PCF value
    float shadow = CascadeShadowMapTexture.SampleCmpLevelZero(PCFSampler, float3(UVD.xy, bestCascade), UVD.z);
	
	// set the shadow to one (fully lit) for positions with no cascade coverage
    shadow = saturate(shadow + 1.0 - any(bestCascadeMask));
	
    return max(minShadowIntensity, shadow);
}

inline float CalcFogFactor(float distToEye, float fogStart, float fogRange)
{
    return saturate((distToEye - fogStart) / fogRange);
}
inline float4 ApplyFog(float4 litColor, float4 fogColor, float fog)
{
    return float4(lerp(litColor.rgb, fogColor.rgb, fog), litColor.a);
}

inline float DistributionBeckmann(float roughness, float NdotH)
{
    // Grazing angles drive NdotH to zero, where the raw form divides by zero and yields NaN
    float a2 = max(roughness * roughness, 1e-4);
    float NdotH2 = max(NdotH * NdotH, 1e-6);
    float r1 = min(1.0 / (4.0 * a2 * NdotH2 * NdotH2), 1e6);
    float r2 = (NdotH2 - 1.0) / (a2 * NdotH2);
    return r1 * exp(r2);
}
inline float GeometryFunction(float NdotL, float NdotH, float NdotV, float VdotH)
{
    float two_NdotH = 2.0 * NdotH;
    float invVdotH = 1.0 / max(VdotH, 1e-4);
    float g1 = (two_NdotH * NdotV) * invVdotH;
    float g2 = (two_NdotH * NdotL) * invVdotH;
    return min(1.0, min(g1, g2));
}
inline float3 FresnelSchlick(float VdotH, float3 F0)
{
    return F0 + (1.0 - F0) * pow(1.0 - VdotH, 5.0);
}

inline float3 DiffusePass(float3 normal, float3 lightDir, float3 lightDiffuseColor)
{
    return max(0, dot(lightDir, normal)) * lightDiffuseColor;
}
// Cook-Torrance spends part of the incoming light on reflection, so the diffuse keeps only what Fresnel reflectance and metallic reflectance do not consume
inline float3 DiffusePassCookTorrance(float3 normal, float3 viewDir, float3 lightDir, float3 lightDiffuseColor, float3 albedo, Material k)
{
    float NdotL = max(0, dot(lightDir, normal));
    if (NdotL <= 0)
    {
        return 0;
    }

    float3 H = normalize(lightDir + viewDir);
    float3 F0 = lerp(float3(0.04, 0.04, 0.04), albedo, k.Metallic);
    float3 kD = (float3(1.0, 1.0, 1.0) - FresnelSchlick(max(0, dot(lightDir, H)), F0)) * (1.0 - k.Metallic);

    // The albedo tints the diffuse once, in the light equation, so this pass stays untinted
    return kD * lightDiffuseColor * (NdotL / PI);
}
// The diffuse model belongs to the material: Lambert for the Phong family, energy conserving for Cook-Torrance
inline float3 DiffusePassMaterial(float3 normal, float3 viewDir, float3 lightDir, float3 lightDiffuseColor, float3 albedo, Material k)
{
    if (k.Algorithm == SPECULAR_ALGORITHM_COOKTORRANCE)
    {
        return DiffusePassCookTorrance(normal, viewDir, lightDir, lightDiffuseColor, albedo, k);
    }

    return DiffusePass(normal, lightDir, lightDiffuseColor);
}
// The Phong specular color is a legacy tint that carries the object albedo: the Cook-Torrance BRDF carries it in F0 instead
inline float3 SpecularTint(Material k, float3 albedo)
{
    if (k.Algorithm == SPECULAR_ALGORITHM_COOKTORRANCE)
    {
        return float3(1.0, 1.0, 1.0);
    }

    return k.Specular * albedo;
}

inline float3 SpecularPassPhong(float3 normal, float3 viewDir, float3 lightDir, float3 lightSpecularColor, Material k)
{
    float3 R = normalize(-reflect(lightDir, normal));
    
    return (pow(max(0, dot(R, viewDir)), k.Shininess)) * lightSpecularColor;
}
inline float3 SpecularPassBlinnPhong(float3 normal, float3 viewDir, float3 lightDir, float3 lightSpecularColor, Material k)
{
    float3 R = reflect(viewDir, normal);
    
    return pow(max(0, dot(R, -lightDir)), k.Shininess) * lightSpecularColor;
}
inline float3 SpecularPassCookTorrance(float3 normal, float3 viewDir, float3 lightDir, float3 lightSpecularColor, float3 albedo, Material k)
{
    float3 specularColor = 0;
    
    float NdotL = max(0, dot(normal, lightDir));
    if (NdotL > 0)
    {
        float3 H = normalize(lightDir + viewDir);
        float NdotH = max(0, dot(normal, H));
        float NdotV = max(0, dot(normal, viewDir));
        float VdotH = max(0, dot(lightDir, H));
        float3 F0 = lerp(float3(0.04, 0.04, 0.04), albedo, k.Metallic);
        
		// Microfacet distribution by Beckmann
        float D = DistributionBeckmann(k.Roughness, NdotH);

		// Geometric shadowing
        float G = GeometryFunction(NdotL, NdotH, NdotV, VdotH);

		// Fresnel reflectance
        float3 F = FresnelSchlick(VdotH, F0);

        specularColor = D * G * F / max(4.0 * NdotV * NdotL, 0.001) * NdotL;
    }
    
    return specularColor * lightSpecularColor;
}
inline float3 SpecularPass(float3 normal, float3 viewDir, float3 lightDir, float3 lightSpecularColor, float3 albedo, Material k)
{
    if (lightSpecularColor.r == 0 && lightSpecularColor.g == 0 && lightSpecularColor.b == 0)
    {
        return 0;
    }
    
    if (k.Algorithm == SPECULAR_ALGORITHM_PHONG)
    {
        return SpecularPassPhong(normal, viewDir, lightDir, lightSpecularColor, k);
    }
    if (k.Algorithm == SPECULAR_ALGORITHM_BLINNPHONG)
    {
        return SpecularPassBlinnPhong(normal, viewDir, lightDir, lightSpecularColor, k);
    }
    if (k.Algorithm == SPECULAR_ALGORITHM_COOKTORRANCE)
    {
        return SpecularPassCookTorrance(normal, viewDir, lightDir, lightSpecularColor, albedo, k);
    }
    
    return 0;
}

inline float3 CalcAmbientHemispheric(float3 ambientDown, float3 ambientRange, float3 normal)
{
	// Convert from [-1, 1] to [0, 1]
    float up = normal.y * 0.5 + 0.5;

	// Calculate the ambient value
    return ambientDown + up * ambientRange;
}
inline float CalcSphericAttenuation(float intensity, float radius, float distance)
{
    if (distance >= radius)
    {
        return 0.0f;
    }

    float attenuation = 0.0f;
    float f = distance / radius;
    float denom = max(1.0f - (f * f), 0.0f);
    if (denom > 0.0f)
    {
        float d = distance / denom;
        float dn = (d / intensity) + 1.0f;

        attenuation = 1.0f / (dn * dn);
    }

    return attenuation;
}
inline float CalcSpotCone(float3 lightDir, float spotAngle, float3 L)
{
    float minCos = cos(spotAngle);
    float maxCos = (minCos + 1.0f) * 0.5f;
    float cosAngle = dot(lightDir, -L);
    return smoothstep(minCos, maxCos, cosAngle);
}

inline float3 ForwardLightEquation(Material k, float3 lAmbient, float3 lDiffuse, float3 lSpecular, float3 albedo)
{
    float3 ambient = k.Ambient * lAmbient;
    float3 emissive = k.Emissive;

    // The albedo tints the lit terms once: the specular is already tinted by its own algorithm
    return (ambient + lDiffuse + emissive) * albedo + SpecularTint(k, albedo) * lSpecular;
}
// The light passes tint the diffuse by the albedo and the specular by its own algorithm, so the albedo only tints
// the ambient and emissive terms here, mirroring ForwardLightEquation
inline float3 DeferredLightEquation(Material k, float3 lAmbient, float3 lDiffuseSpecular, float3 albedo)
{
    float3 ambient = k.Ambient * lAmbient;
    float3 emissive = k.Emissive;

    return (ambient + emissive) * albedo + lDiffuseSpecular;
}

struct ComputeLightsOutput
{
    float3 diffuse;
    float3 specular;
};

// The lod members are packed by GameEnvironment.GetLODDistances(): x = LODDistanceHigh, y = LODDistanceMedium, z = LODDistanceLow
struct ComputeDirectionalLightsInput
{
    DirectionalLight dirLight;
    float3 albedo;
    Material material;
    float3 lod;
    float3 pPosition;
    float3 pNormal;
    float3 ePosition;
    float minShadowIntensity;
    Texture2DArray<float> shadowMap;
};

inline ComputeLightsOutput ComputeDirectionalLightLOD1(ComputeDirectionalLightsInput input)
{
    float3 L = normalize(input.dirLight.DirToLight);
    float3 V = normalize(input.ePosition - input.pPosition);

    float cShadowFactor = 1;
    [flatten]
    if (input.dirLight.CastShadow == 1)
    {
        cShadowFactor = CalcCascadedShadowFactor(
            input.pPosition,
            input.minShadowIntensity,
            input.dirLight.ToShadowSpace,
            input.dirLight.ToCascadeOffsetX,
            input.dirLight.ToCascadeOffsetY,
            input.dirLight.ToCascadeScale,
            input.shadowMap);
    }
    
    ComputeLightsOutput output;

    output.diffuse = DiffusePassMaterial(input.pNormal, V, L, input.dirLight.Diffuse, input.albedo, input.material) * cShadowFactor;
    output.specular = SpecularPass(input.pNormal, V, L, input.dirLight.Specular, input.albedo, input.material) * cShadowFactor;

    return output;
}
// Beyond the medium LOD range a directional light keeps the diffuse-only evaluation of LOD2, so both far tiers share the same code
inline ComputeLightsOutput ComputeDirectionalLightLOD2(ComputeDirectionalLightsInput input)
{
    float3 L = normalize(input.dirLight.DirToLight);

    float cShadowFactor = 1;
    [flatten]
    if (input.dirLight.CastShadow == 1)
    {
        cShadowFactor = CalcCascadedShadowFactor(
            input.pPosition,
            input.minShadowIntensity,
            input.dirLight.ToShadowSpace,
            input.dirLight.ToCascadeOffsetX,
            input.dirLight.ToCascadeOffsetY,
            input.dirLight.ToCascadeScale,
            input.shadowMap);
    }

    float3 V = normalize(input.ePosition - input.pPosition);

    ComputeLightsOutput output;

    output.diffuse = DiffusePassMaterial(input.pNormal, V, L, input.dirLight.Diffuse, input.albedo, input.material) * cShadowFactor;
    output.specular = 0;

    return output;
}
inline ComputeLightsOutput ComputeDirectionalLight(ComputeDirectionalLightsInput input)
{
    float distToEye = length(input.ePosition - input.pPosition);

    if (distToEye < input.lod.x)
    {
        return ComputeDirectionalLightLOD1(input);
    }

    return ComputeDirectionalLightLOD2(input);
}

struct ComputeSpotLightsInput
{
    SpotLight spotLight;
    float3 albedo;
    Material material;
    float3 lod;
    float3 pPosition;
    float3 pNormal;
    float3 ePosition;
    float minShadowIntensity;
    Texture2DArray<float> shadowMap;
};

inline ComputeLightsOutput ComputeSpotLightLOD1(ComputeSpotLightsInput input)
{
    float3 L = input.spotLight.Position - input.pPosition;
    float D = length(L);
    L /= D;

    float attenuation = CalcSphericAttenuation(input.spotLight.Intensity, input.spotLight.Radius, D);
    attenuation *= CalcSpotCone(input.spotLight.Direction, input.spotLight.Angle, L);

    // Outside the radius or the cone the light contributes nothing, so the shadow PCF and the specular pass can be skipped entirely
    if (attenuation <= 0.0)
    {
        return (ComputeLightsOutput) 0;
    }

    float3 V = normalize(input.ePosition - input.pPosition);

    float cShadowFactor = 1;
    [flatten]
    if (input.spotLight.CastShadow == 1 && input.spotLight.MapIndex >= 0)
    {
        cShadowFactor = CalcSpotShadowFactor(
            input.pPosition,
            input.minShadowIntensity,
            input.spotLight.MapIndex,
            input.spotLight.FromLightVP,
            input.shadowMap,
            SHADOW_SAMPLES_HD);
    }

    ComputeLightsOutput output;

    output.diffuse = DiffusePassMaterial(input.pNormal, V, L, input.spotLight.Diffuse, input.albedo, input.material) * attenuation * cShadowFactor;
    output.specular = SpecularPass(input.pNormal, V, L, input.spotLight.Specular, input.albedo, input.material) * attenuation * cShadowFactor;

    return output;
}
inline ComputeLightsOutput ComputeSpotLightLOD2(ComputeSpotLightsInput input)
{
    float3 L = input.spotLight.Position - input.pPosition;
    float D = length(L);
    L /= D;

    float attenuation = CalcSphericAttenuation(input.spotLight.Intensity, input.spotLight.Radius, D);
    attenuation *= CalcSpotCone(input.spotLight.Direction, input.spotLight.Angle, L);

    if (attenuation <= 0.0)
    {
        return (ComputeLightsOutput) 0;
    }

    float cShadowFactor = 1;
    [flatten]
    if (input.spotLight.CastShadow == 1 && input.spotLight.MapIndex >= 0)
    {
        cShadowFactor = CalcSpotShadowFactor(
            input.pPosition,
            input.minShadowIntensity,
            input.spotLight.MapIndex,
            input.spotLight.FromLightVP,
            input.shadowMap,
            SHADOW_SAMPLES_LD);
    }

    float3 V = normalize(input.ePosition - input.pPosition);

    ComputeLightsOutput output;

    output.diffuse = DiffusePassMaterial(input.pNormal, V, L, input.spotLight.Diffuse, input.albedo, input.material) * attenuation * cShadowFactor;
    output.specular = 0;

    return output;
}
inline ComputeLightsOutput ComputeSpotLight(ComputeSpotLightsInput input)
{
    float distToEye = length(input.ePosition - input.pPosition);

    // Deferred lights reach LODDistanceLow, the same distance BaseSceneRenderer uses to cull them from the frustum, so the diffuse-only tier extends to lod.z
    if (distToEye < input.lod.x)
    {
        return ComputeSpotLightLOD1(input);
    }
    else if (distToEye < input.lod.z)
    {
        return ComputeSpotLightLOD2(input);
    }
    else
    {
        return (ComputeLightsOutput) 0;
    }
}

struct ComputePointLightsInput
{
    PointLight pointLight;
    float3 albedo;
    Material material;
    float3 lod;
    float3 pPosition;
    float3 pNormal;
    float3 ePosition;
    float minShadowIntensity;
    TextureCubeArray<float> shadowMapPoint;
};

inline ComputeLightsOutput ComputePointLightLOD1(ComputePointLightsInput input)
{
    float3 L = input.pointLight.Position - input.pPosition;
    float D = length(L);
    L /= D;

    float attenuation = CalcSphericAttenuation(input.pointLight.Intensity, input.pointLight.Radius, D);

    // Beyond the light radius the contribution is zero, so the cube shadow sample and the specular pass can be skipped entirely
    if (attenuation <= 0.0)
    {
        return (ComputeLightsOutput) 0;
    }

    float3 V = normalize(input.ePosition - input.pPosition);

    float cShadowFactor = 1;
    [flatten]
    if (input.pointLight.CastShadow == 1 && input.pointLight.MapIndex >= 0)
    {
        float3 P = input.pPosition - input.pointLight.Position;
        cShadowFactor = CalcPointShadowFactor(P, input.minShadowIntensity, input.pointLight.MapIndex, input.pointLight.PerspectiveValues, input.shadowMapPoint);
    }

    ComputeLightsOutput output;

    output.diffuse = DiffusePassMaterial(input.pNormal, V, L, input.pointLight.Diffuse, input.albedo, input.material) * attenuation * cShadowFactor;
    output.specular = SpecularPass(input.pNormal, V, L, input.pointLight.Specular, input.albedo, input.material) * attenuation * cShadowFactor;

    return output;
}
inline ComputeLightsOutput ComputePointLightLOD2(ComputePointLightsInput input)
{
    float3 L = input.pointLight.Position - input.pPosition;
    float D = length(L);
    L /= D;

    float attenuation = CalcSphericAttenuation(input.pointLight.Intensity, input.pointLight.Radius, D);

    if (attenuation <= 0.0)
    {
        return (ComputeLightsOutput) 0;
    }

    float cShadowFactor = 1;
    [flatten]
    if (input.pointLight.CastShadow == 1 && input.pointLight.MapIndex >= 0)
    {
        float3 P = input.pPosition - input.pointLight.Position;
        cShadowFactor = CalcPointShadowFactor(P, input.minShadowIntensity, input.pointLight.MapIndex, input.pointLight.PerspectiveValues, input.shadowMapPoint);
    }

    float3 V = normalize(input.ePosition - input.pPosition);

    ComputeLightsOutput output;

    output.diffuse = DiffusePassMaterial(input.pNormal, V, L, input.pointLight.Diffuse, input.albedo, input.material) * attenuation * cShadowFactor;
    output.specular = 0;

    return output;
}
inline ComputeLightsOutput ComputePointLight(ComputePointLightsInput input)
{
    float distToEye = length(input.ePosition - input.pPosition);

    // Same range as the spot dispatcher: the diffuse-only tier reaches lod.z because that is how far the lights are sent to the GPU
    if (distToEye < input.lod.x)
    {
        return ComputePointLightLOD1(input);
    }
    else if (distToEye < input.lod.z)
    {
        return ComputePointLightLOD2(input);
    }
    else
    {
        return (ComputeLightsOutput) 0;
    }
}

struct ComputeLightsInput
{
    float3 objectPosition;
    float3 objectNormal;
    float4 objectDiffuseColor;
    float3 albedo;
    Material material;
    float3 eyePosition;
    float3 levelOfDetailRanges;
    HemisphericLight hemiLight;
    DirectionalLight dirLights[MAX_LIGHTS_DIRECTIONAL];
    PointLight pointLights[MAX_LIGHTS_POINT];
    SpotLight spotLights[MAX_LIGHTS_SPOT];
    float minShadowIntensity;
    Texture2DArray<float> shadowMapDir;
    Texture2DArray<float> shadowMapSpot;
    TextureCubeArray<float> shadowMapPoint;
    uint dirLightsCount;
    uint pointLightsCount;
    uint spotLightsCount;
    float fogStart;
    float fogRange;
    float4 fogColor;
};

inline float4 ComputeLightsLOD1(ComputeLightsInput input)
{
    float3 lDiffuse = 0;
    float3 lSpecular = 0;

    float3 V = normalize(input.eyePosition - input.objectPosition);

    float3 lAmbient = CalcAmbientHemispheric(input.hemiLight.AmbientDown, input.hemiLight.AmbientRange, input.objectNormal);

    uint i = 0;

    for (i = 0; i < input.dirLightsCount; i++)
    {
        float cShadowFactor = 1;
        [flatten]
        if (input.dirLights[i].CastShadow == 1)
        {
            cShadowFactor = CalcCascadedShadowFactor(
                input.objectPosition,
                input.minShadowIntensity,
                input.dirLights[i].ToShadowSpace,
                input.dirLights[i].ToCascadeOffsetX,
                input.dirLights[i].ToCascadeOffsetY,
                input.dirLights[i].ToCascadeScale,
                input.shadowMapDir);
        }

        float3 L = normalize(input.dirLights[i].DirToLight);

        float3 cDiffuse = DiffusePassMaterial(input.objectNormal, V, L, input.dirLights[i].Diffuse, input.albedo, input.material);
        float3 cSpecular = SpecularPass(input.objectNormal, V, L, input.dirLights[i].Specular, input.albedo, input.material);

        lDiffuse += (cDiffuse * cShadowFactor);
        lSpecular += (cSpecular * cShadowFactor);
    }

	for (i = 0; i < input.spotLightsCount; i++)
	{
		float3 L = input.spotLights[i].Position - input.objectPosition;
		float D = length(L);
		L /= D;

		float attenuation = CalcSphericAttenuation(input.spotLights[i].Intensity, input.spotLights[i].Radius, D);
		attenuation *= CalcSpotCone(input.spotLights[i].Direction, input.spotLights[i].Angle, L);

		// The light only multiplies the accumulated terms, so a zero attenuation makes the whole iteration a no-op and the expensive shadow PCF can be skipped
		if (attenuation <= 0.0)
		{
			continue;
		}

		float cShadowFactor = 1;
		[flatten]
		if (input.spotLights[i].CastShadow == 1 && input.spotLights[i].MapIndex >= 0)
		{
			cShadowFactor = CalcSpotShadowFactor(
				input.objectPosition,
				input.minShadowIntensity,
				input.spotLights[i].MapIndex,
				input.spotLights[i].FromLightVP,
				input.shadowMapSpot,
				SHADOW_SAMPLES_HD);
		}

		float3 cDiffuse = DiffusePassMaterial(input.objectNormal, V, L, input.spotLights[i].Diffuse, input.albedo, input.material);
		float3 cSpecular = SpecularPass(input.objectNormal, V, L, input.spotLights[i].Specular, input.albedo, input.material);

		lDiffuse += (cDiffuse * cShadowFactor * attenuation);
		lSpecular += (cSpecular * cShadowFactor * attenuation);
	}

    for (i = 0; i < input.pointLightsCount; i++)
    {
        float3 L = input.pointLights[i].Position - input.objectPosition;
        float D = length(L);
        L /= D;

        float attenuation = CalcSphericAttenuation(input.pointLights[i].Intensity, input.pointLights[i].Radius, D);

        // Same as the spot loop: a zero attenuation contributes nothing
        if (attenuation <= 0.0)
        {
            continue;
        }

        float cShadowFactor = 1;
        [flatten]
        if (input.pointLights[i].CastShadow == 1 && input.pointLights[i].MapIndex >= 0)
        {
            float3 P = input.objectPosition - input.pointLights[i].Position;
            cShadowFactor = CalcPointShadowFactor(
                P,
                input.minShadowIntensity,
                input.pointLights[i].MapIndex,
                input.pointLights[i].PerspectiveValues,
                input.shadowMapPoint);
        }

        float3 cDiffuse = DiffusePassMaterial(input.objectNormal, V, L, input.pointLights[i].Diffuse, input.albedo, input.material);
        float3 cSpecular = SpecularPass(input.objectNormal, V, L, input.pointLights[i].Specular, input.albedo, input.material);

        lDiffuse += (cDiffuse * cShadowFactor * attenuation);
        lSpecular += (cSpecular * cShadowFactor * attenuation);
    }

    float3 light = ForwardLightEquation(input.material, lAmbient, lDiffuse, lSpecular, input.albedo);

    return float4(light, input.objectDiffuseColor.a);
}
inline float4 ComputeLightsLOD2(ComputeLightsInput input)
{
    float3 lDiffuse = 0;

    float3 V = normalize(input.eyePosition - input.objectPosition);

    float3 lAmbient = CalcAmbientHemispheric(input.hemiLight.AmbientDown, input.hemiLight.AmbientRange, input.objectNormal);

    uint i = 0;

    for (i = 0; i < input.dirLightsCount; i++)
    {
        float cShadowFactor = 1;
        [flatten]
        if (input.dirLights[i].CastShadow == 1)
        {
            cShadowFactor = CalcCascadedShadowFactor(
                input.objectPosition,
                input.minShadowIntensity,
                input.dirLights[i].ToShadowSpace,
                input.dirLights[i].ToCascadeOffsetX,
                input.dirLights[i].ToCascadeOffsetY,
                input.dirLights[i].ToCascadeScale,
                input.shadowMapDir);
        }

        float3 L = normalize(input.dirLights[i].DirToLight);

        float3 cDiffuse = DiffusePassMaterial(input.objectNormal, V, L, input.dirLights[i].Diffuse, input.albedo, input.material);

        lDiffuse += (cDiffuse * cShadowFactor);
    }

	for (i = 0; i < input.spotLightsCount; i++)
	{
		float3 L = input.spotLights[i].Position - input.objectPosition;
		float D = length(L);
		L /= D;

		float attenuation = CalcSphericAttenuation(input.spotLights[i].Intensity, input.spotLights[i].Radius, D);
		attenuation *= CalcSpotCone(input.spotLights[i].Direction, input.spotLights[i].Angle, L);

		if (attenuation <= 0.0)
		{
			continue;
		}

		float cShadowFactor = 1;
		[flatten]
		if (input.spotLights[i].CastShadow == 1 && input.spotLights[i].MapIndex >= 0)
		{
			cShadowFactor = CalcSpotShadowFactor(
				input.objectPosition,
				input.minShadowIntensity,
				input.spotLights[i].MapIndex,
				input.spotLights[i].FromLightVP,
				input.shadowMapSpot,
				SHADOW_SAMPLES_LD);
		}

		float3 cDiffuse = DiffusePassMaterial(input.objectNormal, V, L, input.spotLights[i].Diffuse, input.albedo, input.material);

		lDiffuse += (cDiffuse * cShadowFactor * attenuation);
	}

    for (i = 0; i < input.pointLightsCount; i++)
    {
        float3 L = input.pointLights[i].Position - input.objectPosition;
        float D = length(L);
        L /= D;

        float attenuation = CalcSphericAttenuation(input.pointLights[i].Intensity, input.pointLights[i].Radius, D);

        if (attenuation <= 0.0)
        {
            continue;
        }

        float cShadowFactor = 1;
        [flatten]
        if (input.pointLights[i].CastShadow == 1 && input.pointLights[i].MapIndex >= 0)
        {
            float3 P = input.objectPosition - input.pointLights[i].Position;
            cShadowFactor = CalcPointShadowFactor(
                P,
                input.minShadowIntensity,
                input.pointLights[i].MapIndex,
                input.pointLights[i].PerspectiveValues,
                input.shadowMapPoint);
        }

        float3 cDiffuse = DiffusePassMaterial(input.objectNormal, V, L, input.pointLights[i].Diffuse, input.albedo, input.material);

        lDiffuse += (cDiffuse * cShadowFactor * attenuation);
    }

    float3 light = ForwardLightEquation(input.material, lAmbient, lDiffuse, 0, input.albedo);

    return float4(light, input.objectDiffuseColor.a);
}
inline float4 ComputeLightsLOD3(ComputeLightsInput input)
{
    float3 lDiffuse = 0;

    float3 V = normalize(input.eyePosition - input.objectPosition);

    float3 lAmbient = CalcAmbientHemispheric(input.hemiLight.AmbientDown, input.hemiLight.AmbientRange, input.objectNormal);

    uint i = 0;

    for (i = 0; i < input.dirLightsCount; i++)
    {
        float cShadowFactor = 1;
        [flatten]
        if (input.dirLights[i].CastShadow == 1)
        {
            cShadowFactor = CalcCascadedShadowFactor(
                input.objectPosition,
                input.minShadowIntensity,
                input.dirLights[i].ToShadowSpace,
                input.dirLights[i].ToCascadeOffsetX,
                input.dirLights[i].ToCascadeOffsetY,
                input.dirLights[i].ToCascadeScale,
                input.shadowMapDir);
        }

        float3 L = normalize(input.dirLights[i].DirToLight);

        float3 cDiffuse = DiffusePassMaterial(input.objectNormal, V, L, input.dirLights[i].Diffuse, input.albedo, input.material);

        lDiffuse += (cDiffuse * cShadowFactor);
    }

    float3 light = ForwardLightEquation(input.material, lAmbient, lDiffuse, 0, input.albedo);

    return float4(light, input.objectDiffuseColor.a);
}
inline float4 ComputeLights(ComputeLightsInput input)
{
    // The palette diffuse joins the object albedo here, once, so every tier and every light shares the same albedo
    input.albedo = input.objectDiffuseColor.rgb * input.material.Diffuse.rgb;

    float distToEye = length(input.eyePosition - input.objectPosition);

    float fog = 0;
    if (input.fogRange > 0)
    {
        fog = CalcFogFactor(distToEye, input.fogStart, input.fogRange);
        if (fog >= 1)
        {
            return input.fogColor;
        }
    }
    
    float4 color = 0;
    // Forward tiers stop at LODDistanceMedium, where only the directional lights survive as LOD3
    if (distToEye < input.levelOfDetailRanges.x)
    {
        color = ComputeLightsLOD1(input);
    }
    else if (distToEye < input.levelOfDetailRanges.y)
    {
        color = ComputeLightsLOD2(input);
    }
    else
    {
        color = ComputeLightsLOD3(input);
    }

    return ApplyFog(color, input.fogColor, fog);
}

#endif
