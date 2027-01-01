#ifndef __HELPERS_INCLUDED__
#define __HELPERS_INCLUDED__

#ifndef FLOAT_ZEROTOLERANCE
#define FLOAT_ZEROTOLERANCE 1E-06f
#endif

#ifndef FLOAT_MAX
#define FLOAT_MAX 3.402823466e+38F
#endif

#ifndef PI
#define PI 3.14159265
#endif

#ifndef TWO_PI
#define TWO_PI 6.28318530
#endif

#ifndef GOLDEN_ANGLE
#define GOLDEN_ANGLE 2.39996323
#endif

#ifndef CHANNEL_ALL
#define CHANNEL_ALL 	0
#endif
#ifndef CHANNEL_RED
#define CHANNEL_RED 	1
#endif
#ifndef CHANNEL_GREEN
#define CHANNEL_GREEN	2
#endif
#ifndef CHANNEL_BLUE
#define CHANNEL_BLUE	3
#endif
#ifndef CHANNEL_ALPHA
#define CHANNEL_ALPHA	4
#endif
#ifndef CHANNEL_NALPHA
#define CHANNEL_NALPHA	5
#endif

inline float4 GetChannel(float4 color, uint channel) 
{
	if (channel == CHANNEL_ALL)
	{
		return color;
	}
	else if (channel == CHANNEL_RED)
	{
		return float4(color.rrr, 1);
	}
	else if (channel == CHANNEL_GREEN)
	{
		return float4(color.ggg, 1);
	}
	else if (channel == CHANNEL_BLUE)
	{
		return float4(color.bbb, 1);
	}
	else if (channel == CHANNEL_ALPHA)
	{
		return float4(color.aaa, 1);
	}
	else if (channel == CHANNEL_NALPHA)
	{
		return float4(color.rgb, 1);
	}
	else
	{
		return color;
	}
}

inline float2 EncodeColor(float3 rgb24)
{
	// scale up to 8-bit
	rgb24 *= 255.0f;

	// remove the 3 LSB of red and blue, and the 2 LSB of green
	int3 rgb16 = rgb24 / int3(8, 4, 8);

	// split the green at bit 3 (we'll keep the 6 bits around the split)
	float greenSplit = rgb16.g / 8.0f;

	// pack it up (capital G's are MSB, the rest are LSB)
	float2 packed;
	packed.x = rgb16.r * 8 + floor(greenSplit); // rrrrrGGG
	packed.y = frac(greenSplit) * 256 + rgb16.b; // gggbbbbb

	// scale down and return
	packed /= 255.0f;

	return packed;
}
inline float3 DecodeColor(float2 packed)
{
	// scale up to 8-bit
	packed *= 255.0f;

	// round and split the packed bits
	float2 split = round(packed) / 8; // first component at bit 3
	split.y /= 4; // second component at bit 5

	// unpack (obfuscated yet optimized crap follows)
	float3 rgb16 = 0.0f.rrr;
	rgb16.gb = frac(split) * 256;
	rgb16.rg += floor(split) * 4;
	rgb16.r *= 2;

	// scale down and return
	rgb16 /= 255.0f;

	return rgb16;
}

inline float4 HDR(float4 color, float exposure)
{
	float4 hdrColor = float4(color.rgb * exposure, color.a);

	hdrColor.r = hdrColor.r < 1.413f ? pow(abs(hdrColor.r) * 0.38317f, 1.0f / 2.2f) : 1.0f - exp(-hdrColor.r);
	hdrColor.g = hdrColor.g < 1.413f ? pow(abs(hdrColor.g) * 0.38317f, 1.0f / 2.2f) : 1.0f - exp(-hdrColor.g);
	hdrColor.b = hdrColor.b < 1.413f ? pow(abs(hdrColor.b) * 0.38317f, 1.0f / 2.2f) : 1.0f - exp(-hdrColor.b);

	return hdrColor;
}

inline float roll(float rnd, float min, float max)
{
	return min + (rnd * (max - min));
}

static const float2 BillboardTexCoords[8] =
{
	float2(0.0f, 1.0f),
	float2(0.0f, 0.0f),
	float2(1.0f, 1.0f),
	float2(1.0f, 0.0f),
	float2(1.0f, 1.0f),
	float2(1.0f, 0.0f),
	float2(0.0f, 1.0f),
	float2(0.0f, 0.0f)
};

void BuildQuad(float3 centerWorld, float halfWidth, float halfHeight, float3 up, float3 right, float3 displacement, inout float4 vertices[4])
{
	vertices[0] = float4(centerWorld + halfWidth * right - halfHeight * up, 1.0f) + float4(displacement, 0.0f);
	vertices[1] = float4(centerWorld + halfWidth * right + halfHeight * up, 1.0f) + float4(displacement, 0.0f);
	vertices[2] = float4(centerWorld - halfWidth * right - halfHeight * up, 1.0f) + float4(displacement, 0.0f);
	vertices[3] = float4(centerWorld - halfWidth * right + halfHeight * up, 1.0f) + float4(displacement, 0.0f);
}

// Wind sway for foliage cards: gusts travel across the field along the wind direction, two sway
// octaves decorrelated per instance, and the amplitude scales with the wind strength.
// The shape comes from WindParameters (Foliage component), uploaded in cbPerPatch
struct WindSwayParams
{
	float gustSpeed;
	float gustDepth;
	float gustWaveLength;
	float swaySpeed;
	float swayWaveLength;
	float swayAmplitude;
	float octave2Speed;
	float octave2Amplitude;
};

float3 CalcWindTranslation(float totalTime, float random, float3 pos, float3 windDirection, float windStrength, float bladeHeight, WindSwayParams wind)
{
	// WindDirection points to where the wind comes from; the blades are pushed downwind, i.e. the
	// opposite direction, so they are pushed away instead of being drawn toward the source.
	float2 windDir = -windDirection.xz;
	float windLength = length(windDir);
	windDir = (windLength > 1e-4f) ? windDir / windLength : float2(1.0f, 0.0f);

	float along = dot(pos.xz, windDir);
	float phase = random * 6.2831853f;
	// Gust envelope as an asymmetric pulse: quick attack, then a long lingering release. Plants hit
	// by the wave stay leaned and keep oscillating until the band has fully passed, instead of
	// snapping back the moment the sine falls; gustDepth controls the contrast (1 = stand still
	// outside the pulse). The persistence lives in the envelope shape, so it stays stateless.
	float gustPhase = totalTime * wind.gustSpeed - along * wind.gustWaveLength;
	float u = frac(gustPhase * 0.15915494f);
	float attack = smoothstep(0.0f, 0.10f, u);
	float envelope = attack * (1.0f - smoothstep(0.10f, 1.0f, u));
	float gust = lerp(1.0f, envelope, wind.gustDepth);
	// Two traveling octaves so neighbouring plants never sway in sync
	float sway = sin(totalTime * wind.swaySpeed - along * wind.swayWaveLength + phase)
		+ wind.octave2Amplitude * sin(totalTime * wind.octave2Speed - along * wind.swayWaveLength * 2.0f + phase * 1.618f);
	sway *= gust * windStrength * wind.swayAmplitude * (0.5f + 0.5f * random);

	// Vertical droop: treat the blade as a rod of length bladeHeight pivoting at its base. The
	// horizontal sway maps to a bend angle; the tip swings on a circle of radius h, so it drops as
	// it leans and lays fully toward the ground once the bend saturates. Horizontal uses h*sin so the
	// card rotates instead of stretching when the sway overshoots h.
	float h = max(bladeHeight, 1e-4f);
	float sinBend = clamp(sway / h, -1.0f, 1.0f);
	float droop = h * (1.0f - sqrt(1.0f - sinBend * sinBend));

	return pos + float3(windDir.x, 0.0f, windDir.y) * (h * sinBend) - float3(0.0f, droop, 0.0f);
}

float Hash(float2 p)
{
	float h = dot(p, float2(127.1, 311.7));
	return frac(sin(h) * 43758.5453123);
}
float Hash(float3 p)
{
    float h = dot(p, float3(12.9898, 78.233, 37.719));
    return frac(sin(h) * 43758.5453123);
}

float Noise(in float2 p)
{
	float2 i = floor(p);
	float2 f = frac(p);
	float2 u = f * f * (3.0 - 2.0 * f);
	return -1.0 + 2.0 * lerp(lerp(Hash(i + float2(0.0, 0.0)), Hash(i + float2(1.0, 0.0)), u.x), lerp(Hash(i + float2(0.0, 1.0)), Hash(i + float2(1.0, 1.0)), u.x), u.y);
}

inline float3 NormalSampleToWorldSpace(float3 normalMapSample, float3 normalW, float3 tangentW)
{
	//Uncompress each component from [0,1] to [-1,1].
	float3 normalT = (2.0f * normalMapSample) - 1.0f;

	// The tangent arrives skewed after skinning, interpolation or non-uniform scaling, so it is projected over the plane
	// perpendicular to the normal before building the basis. The TBN matrix has to be orthonormal for the map to line up
	float3 normal = normalize(normalW);
	float3 tangent = normalize(tangentW - normal * dot(normal, tangentW));
	float3 binormalW = cross(normal, tangent);

	return normalize((normalT.x * tangent) + (normalT.y * binormalW) + (normalT.z * normal));
}

inline float2 MapUVToScreenPixel(float2 uv, float2 screen)
{
	float2 p = 0.5 * float2(uv.x, -uv.y) + 0.5f;

	return float2(screen.x * p.x, screen.y * p.y);
}

inline bool PixelIntoRectangle(float2 pixel, float4 rectangle)
{
	return (
		pixel.x >= rectangle.x &&
		pixel.x <= rectangle.x + rectangle.z &&
		pixel.y >= rectangle.y &&
		pixel.y <= rectangle.y + rectangle.w);
}

#endif
