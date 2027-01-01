#ifndef __BUILTIN_INCLUDED__
#define __BUILTIN_INCLUDED__

struct Globals
{
    float4 FogColor;

    float3 LOD;
    float ShadowIntensity;

    float FogStart;
    float FogRange;
    float2 ScreenResolution;
};

struct PerFrame
{
    float4x4 ViewProjection;

    float4x4 OrthoViewProjection;

    float3 EyePosition;
    float PAD1;

    float TotalTime;
    float ElapsedTime;
    float2 PAD2;

    float3 WindDirection;
    float WindStrength;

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
