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

// Palette entries are contiguous, so a cursor walk replaces the per-load division and modulo by the palette width.
// The cursor wraps to the next row when the current one is exhausted.
inline float4 LoadMaterialEntry(Texture2D materialsTexture, inout uint col, inout uint row, uint paletteWidth)
{
    float4 value = materialsTexture.Load(uint3(col, row, 0));

    col++;
    if (col >= paletteWidth)
    {
        col = 0;
        row++;
    }

    return value;
}
inline Material GetMaterialData(Texture2D materialsTexture, uint materialIndex, uint paletteWidth)
{
    uint baseIndex = MATERIAL_STRIDE * materialIndex;

    uint col = baseIndex % paletteWidth;
    uint row = baseIndex / paletteWidth;

    float4 mat1 = LoadMaterialEntry(materialsTexture, col, row, paletteWidth);
    float4 mat2 = LoadMaterialEntry(materialsTexture, col, row, paletteWidth);
    float4 mat3 = LoadMaterialEntry(materialsTexture, col, row, paletteWidth);
    float4 mat4 = LoadMaterialEntry(materialsTexture, col, row, paletteWidth);
    float4 mat5 = LoadMaterialEntry(materialsTexture, col, row, paletteWidth);
    float4 mat6 = LoadMaterialEntry(materialsTexture, col, row, paletteWidth);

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
