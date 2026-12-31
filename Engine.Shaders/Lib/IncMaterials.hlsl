#ifndef __MATERIALS_INCLUDED__
#define __MATERIALS_INCLUDED__

#ifndef SPECULAR_ALGORITHM_PHONG
#define SPECULAR_ALGORITHM_PHONG 		0
#endif
#ifndef SPECULAR_ALGORITHM_BLINNPHONG
#define SPECULAR_ALGORITHM_BLINNPHONG 	1
#endif
#ifndef SPECULAR_ALGORITHM_COOKTORRANCE
#define SPECULAR_ALGORITHM_COOKTORRANCE	2
#endif

// Must match BufferMaterials.Pack() entry count
#ifndef MATERIAL_STRIDE
#define MATERIAL_STRIDE 6
#endif

struct Material
{
    float4 Diffuse : DIFFUSE;
    float3 Specular : SPECULAR;
    float Shininess : SHININESS;
    float3 Emissive : EMISSIVE;
    float Metallic : METALLIC;
    float3 Ambient : AMBIENT;
    float Roughness : ROUGHNESS;
    
    uint Algorithm : ALGORITHM;
};

inline Material GetMaterialData(StructuredBuffer<float4> materialsBuffer, uint materialIndex)
{
    uint baseIndex = MATERIAL_STRIDE * materialIndex;

    float4 mat1 = materialsBuffer[baseIndex];
    float4 mat2 = materialsBuffer[baseIndex + 1];
    float4 mat3 = materialsBuffer[baseIndex + 2];
    float4 mat4 = materialsBuffer[baseIndex + 3];
    float4 mat5 = materialsBuffer[baseIndex + 4];
    float4 mat6 = materialsBuffer[baseIndex + 5];

    Material mat;

    mat.Algorithm = uint(mat1.r);

    mat.Metallic = clamp(mat2.r, 0.0, 1.0);
    mat.Roughness = clamp(mat2.g, 0.01, 1.0);

    mat.Diffuse = mat3;

    mat.Emissive = mat4.rgb;

    mat.Ambient = mat5.rgb;

    mat.Specular = mat6.rgb;
    mat.Shininess = mat6.a;

    return mat;
}

#endif
