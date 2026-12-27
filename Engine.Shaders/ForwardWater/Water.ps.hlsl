#include "..\Lib\IncBuiltIn.hlsl"
#include "..\Lib\IncLights.hlsl"
#include "..\Lib\IncScattering.hlsl"

cbuffer cbPerFrame : register(b0)
{
	PerFrame gPerFrame;
};

cbuffer cbDirectionals : register(b1)
{
	uint gDirLightsCount;
	DirectionalLight gDirLights[MAX_LIGHTS_DIRECTIONAL];
};

cbuffer cbPerWater : register(b2)
{
	float gWaveHeight;
	float gWaveChoppy;
	float gWaveSpeed;
	float gWaveFrequency;

	float4 gWaterColor;

	float3 gBaseColor;
	float PAD21;

	uint gSteps;
	uint gGeometryIterations;
	uint gColorIterations;
	float gRefractionEnabled;
	float gPlanarReflectionEnabled;
	float gUnderwater;
};

// Resolved opaque scene for the water refraction effect (gRefractionEnabled selects it)
Texture2D gRefractionTarget : register(t0);
SamplerState samplerRefraction : register(s0);

// Mirrored opaque scene for the water planar reflection (gPlanarReflectionEnabled selects it)
Texture2D gPlanarReflection : register(t1);
SamplerState samplerPlanarReflection : register(s1);

// Scattering sky parameters, mirroring the sky scattering constant buffer layout
// (Enabled is a flag to fall back to the procedural gradient when there is no scattering sky)
cbuffer cbWaterSky : register(b3)
{
	float4 gSkySphereRadii;
	float4 gSkyScatteringCoeffs;
	float4 gSkyInvWaveLength;
	float4 gSkyMisc;
	float4 gSkyBackColor;
	float3 gSkyLightDirection;
	float gSkyHDRExposure;
	uint gSkySamples;
	float gSkyEnabled;
};

static const float2x2 octaveMatrix = float2x2(1.6, 1.2, -1.6, 1.2);
static const float waterShinniness = 60.0f;
static const float specularPassNRM = (waterShinniness + 8.0) / (PI * 8.0);
static const float positionEpsilonNRM = (0.1f / 10000.0f);

// Sea geometry
float Octave(float2 uv, float choppy)
{
	uv += Noise(uv);
	float2 wv = 1.0 - abs(sin(uv));
	float2 swv = abs(cos(uv));
	wv = lerp(wv, swv, wv);
	float v = 1.0 - pow(max(0, wv.x * wv.y), 0.65);
	return pow(max(0, v), choppy);
}
float Map(float3 position, float time, uint iterations)
{
	float freq = gWaveFrequency;
	float amp = gWaveHeight;
	float choppy = gWaveSpeed;
	float2 uv = position.xz;

	float h = 0.0;
	for (uint i = 0; i < iterations; i++)
	{
		float d = Octave((uv + time) * freq, choppy) + Octave((uv - time) * freq, choppy);

		h += d * amp;
		uv = mul(uv, octaveMatrix);
		freq *= 1.9;
		amp *= 0.22;
		choppy = lerp(choppy, 1.0, 0.2);
	}
	return position.y - h;
}
float3 GetNormal(float3 position, float epsilon, float time)
{
	float3 n;
	n.y = Map(position, time, gColorIterations);
	n.x = Map(position + float3(epsilon, 0, 0), time, gColorIterations) - n.y;
	n.z = Map(position + float3(0, 0, epsilon), time, gColorIterations) - n.y;
	n.y = epsilon;
	return normalize(n);
}
float3 HeightMapTracing(float3 eyePos, float3 eyeDir, float time)
{
	float3 p = 0;

	float tx = 1000.0;
	float hx = Map(eyePos + eyeDir * tx, time, gGeometryIterations);
	if (hx > 0.0)
	{
		return tx;
	}

	float tm = 0.0;
	float hm = Map(eyePos + eyeDir * tm, time, gGeometryIterations);
	float tmid = 0.0;
	for (uint i = 0; i < gSteps; i++)
	{
		tmid = lerp(tm, tx, hm / (hm - hx));
		p = eyePos + eyeDir * tmid;
		float hmid = Map(p, time, gGeometryIterations);
		if (hmid < 0.0)
		{
			tx = tmid;
			hx = hmid;
		}
		else
		{
			tm = tmid;
			hm = hmid;
		}
	}

	return p;
}

// Water lighting
void GetLightColor(DirectionalLight light, float3 normal, float3 eyeDir, out float3 diffusePass, out float3 specularPass)
{
	float3 lightDir = normalize(-light.DirToLight);

	Material mat = (Material)0;
	mat.Shininess = waterShinniness;

	diffusePass = DiffusePass(normal, -lightDir, light.Diffuse).rgb;
	specularPass = SpecularPassBlinnPhong(normal, eyeDir, lightDir, 0, mat).rgb;
}
float3 GetSkyColorDir(float3 rayDir)
{
	if (gSkyEnabled > 0.5f)
	{
		// rayDir is the direction whose atmosphere must be sampled (a reflected ray above
		// the water, or the transmitted ray when looking up from below the water)
		float4 colorM;
		float4 colorR;
		float3 rayPos;
		vertexPhase(
			gSkySamples, rayDir, gSkyLightDirection, gSkyBackColor,
			gSkySphereRadii, gSkyScatteringCoeffs, gSkyInvWaveLength, gSkyMisc,
			colorM, colorR, rayPos);

		return HDR(pixelPhase(gSkyLightDirection, rayPos, colorR, colorM), gSkyHDRExposure).rgb;
	}

	rayDir.y = max(rayDir.y, 0.0);

	return float3(pow(1.0 - rayDir.y, 2.0), 1.0 - rayDir.y, 0.6 + (1.0 - rayDir.y) * 0.4);
}
float3 GetSkyColor(float3 eyeDir, float3 normal)
{
	// The incident ray is the view ray toward the surface (-eyeDir); its reflection
	// points to the sky and must be the direction sampled by the scattering
	return GetSkyColorDir(reflect(-eyeDir, normal));
}
float3 GetSeaColor(float3 position, float3 normal, float3 eyeDir, float3 diffuse, float3 specular, float epsilon, float2 screenUv)
{
	float ambient = 0.3333;

	if (gUnderwater > 0.5f)
	{
		// Underwater view: Snell's window. Near the vertical, the world above is seen through
		// the surface (the mirrored geometry texture, falling back to the scattering sky along
		// the transmitted ray); beyond the critical angle the surface totally internally
		// reflects and only the deep water color remains
		float cosView = saturate(dot(-eyeDir, normal));
		float window = smoothstep(0.45f, 0.62f, cosView);

		// Waves bend the ray crossing the surface: distort both the seen-above texture and the
		// sky direction sampled through the window. The ocean wave slopes are gentle, so the
		// normal's horizontal component is amplified to make the ripple clearly readable
		float3 aboveDir = normalize(-eyeDir + float3(normal.xz * 0.5f, 0.0f));

		float3 above;
		if (gRefractionEnabled > 0.5f)
		{
			// From below, the resolved opaque scene holds the world above the water as seen
			// by the main camera (the water draws later in post-resolve), so it is the correct
			// "through the window" content; the mirrored pass only shows the sky from below
			float2 aboveUv = screenUv + normal.xz * 0.2f;
			above = gRefractionTarget.Sample(samplerRefraction, aboveUv).rgb;
		}
		else
		{
			above = GetSkyColorDir(aboveDir);
		}
		// Mild absorption tint: enough to read as water, light enough to keep the sky readable
		above = lerp(above, above * gWaterColor.rgb, 0.45f);

		float3 deep = gWaterColor.rgb * 0.22f + diffuse * gWaterColor.rgb * 0.18f;

		float3 color = lerp(deep, above, window);
		color += specular * specularPassNRM;
		return color;
	}

	// Refract the resolved opaque scene, distorted by the waves and tinted by the water color.
	// Falls back to the procedural bottom color when the resolve texture is not available
	float3 refracted;
	if (gRefractionEnabled > 0.5f)
	{
		// Isotropic wave-based distortion. A view-dependent (Snell) offset has a large
		// horizontal component at grazing angles and drags object silhouettes across the
		// water; a small isotropic offset distorts without directional smearing
		float2 refractUv = screenUv + normal.xz * 0.01;
		float3 background = gRefractionTarget.Sample(samplerRefraction, refractUv).rgb;

		// Far backgrounds fade toward the water color (absorption approximation)
		float depthFade = saturate(epsilon * 6.0);
		background = lerp(background, gWaterColor.rgb, depthFade * 0.5);
		refracted = background * gWaterColor.rgb;
	}
	else
	{
		refracted = (gBaseColor + pow(diffuse * 0.4 + float3(0.6, 0.6, 0.6), 80.0) * gWaterColor.rgb * 0.12) * clamp(ambient * 1.5f, 0.1, 1);
	}

	float3 reflected;
	float reflMask = 0.0f;
	float3 reflTex = 0;
	if (gPlanarReflectionEnabled > 0.5f)
	{
		//The reflection target is cleared with alpha 0 and only the mirrored geometry writes
		//alpha 1, so alpha acts as the presence mask: texels without mirrored geometry fall
		//back to the procedural sky (mirrored ray through GetSkyColor) and the reflection
		//does not depend on rasterizing the sky into the target.
		//Wave-driven isotropic distortion like the refraction offset. The mirror reflection must
		//stay readable as the mirrored silhouette projected on the plane (narrow at the waterline,
		//stretching toward the eye for elevated parts), so the offset is kept to a few pixels of
		//shimmer instead of the refraction's stronger smear
		float2 reflUv = screenUv + normal.xz * 0.004;
		float4 reflSample = gPlanarReflection.Sample(samplerPlanarReflection, reflUv);
		reflTex = reflSample.rgb;
		reflMask = step(0.5f, reflSample.a);
		reflected = lerp(GetSkyColor(eyeDir, normal), reflTex, reflMask);
	}
	else
	{
		reflected = GetSkyColor(eyeDir, normal) * clamp(ambient * 2, 0.1, 1);
	}
	float cosTheta = saturate(dot(normal, eyeDir));
	float fresnel = 0.02 + 0.98 * pow(1.0 - cosTheta, 5.0);

	float attenuation = max(1.0 - epsilon, 0.0) * 0.18;

	float3 color = lerp(refracted, reflected, fresnel);
	color += gWaterColor.rgb * (position.y - gWaveHeight) * attenuation;
	color += specular * specularPassNRM;

	return color;
}
float GetSeaAlpha(float distToEye, float alpha)
{
	float trDistance = (1 - alpha) * 500;

	return min(((distToEye / trDistance) * (1 - alpha)) + alpha, 1);
}

struct PSVertex
{
    float4 positionHomogeneous : SV_POSITION;
    float3 positionWorld : POSITION;
};

float4 main(PSVertex input) : SV_TARGET
{
	float3 eyePos = gPerFrame.EyePosition;
	float3 eyeDir = eyePos - input.positionWorld;
	float distToEye = length(eyeDir);
	eyeDir /= distToEye;

	// Get the current time    
	float time = (1.0f + gPerFrame.TotalTime * gWaveSpeed);

	// Move position to origin level for tracing
	eyePos.y -= input.positionWorld.y;
	// Get the geometry (position and normal)
	float3 hmPosition = HeightMapTracing(eyePos, -eyeDir, time);
	float3 toPosition = hmPosition - eyePos;
	float epsilon = dot(toPosition, toPosition) * positionEpsilonNRM;
	float3 hmNormal = GetNormal(hmPosition, epsilon, time);

	float fog = 0;
	if (gPerFrame.FogRange > 0)
	{
		fog = CalcFogFactor(distToEye, gPerFrame.FogStart, gPerFrame.FogRange);
	}

	if (fog >= 1)
	{
		return float4(gPerFrame.FogColor.rgb, 1);
	}
	else
	{
		// Do light color
		float3 lDiffuse = 0;
		float3 lSpecular = 0;
		if (gDirLightsCount > 0)
		{
			for (uint i = 0; i < gDirLightsCount; i++)
			{
				float3 diffuse = 0;
				float3 specular = 0;
				GetLightColor(gDirLights[i], hmNormal, eyeDir, diffuse, specular);
				lDiffuse += diffuse;
				lSpecular += specular;
			}
		}

		// Do sea color
		float2 screenUv = input.positionHomogeneous.xy / gPerFrame.ScreenResolution;
		float3 color = GetSeaColor(hmPosition, hmNormal, eyeDir, saturate(lDiffuse), lSpecular, epsilon, screenUv);
		float alpha = GetSeaAlpha(distToEye, gWaterColor.a);

		return float4(lerp(color, gPerFrame.FogColor.rgb, fog), alpha);
	}
}
