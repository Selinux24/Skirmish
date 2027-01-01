#ifndef __BUILTIN_INCLUDED__
#define __BUILTIN_INCLUDED__

struct Globals
{
    float4 PAD0;
};

struct PerFrame
{
    float4x4 ViewProjection;
    
    float4x4 OrthoViewProjection;
    
    float3 EyePosition;
    float PAD0;
    
    float2 ScreenResolution;
    float TotalTime;
    float ElapsedTime;

    float3 LOD;
    float ShadowIntensity;
    
    float4 FogColor;

    float FogStart;
    float FogRange;

    float WindStrength;
    float PAD1;

    float3 WindDirection;

    float GustSpeed;
    float GustDepth;
    float GustWaveLength;
    float SwaySpeed;

    float SwayWaveLength;
    float SwayAmplitude;
    float Octave2Speed;
    float Octave2Amplitude;
};

#endif
