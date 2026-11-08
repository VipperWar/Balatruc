// Devuelve 0 donde la niebla toca la geometría y 1 a partir de 'fadeDistance'.
// Funciona con cámara ortográfica y con cámara en perspectiva.
void NieblaDepthFade_float(float2 ScreenUV, float3 PositionWS, float FadeDistance, out float Fade)
{
#ifdef SHADERGRAPH_PREVIEW
    Fade = 1;
#else
    float rawDepth = SHADERGRAPH_SAMPLE_SCENE_DEPTH(ScreenUV);
    float sceneEye;

    if (unity_OrthoParams.w == 1.0)
    {
        // En ortográfica la profundidad ya es lineal entre near y far
        #if UNITY_REVERSED_Z
            rawDepth = 1.0 - rawDepth;
        #endif
        sceneEye = lerp(_ProjectionParams.y, _ProjectionParams.z, rawDepth);
    }
    else
    {
        sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
    }

    // Profundidad del propio fragmento de niebla
    float fragEye = -TransformWorldToView(PositionWS).z;

    Fade = saturate((sceneEye - fragEye) / max(FadeDistance, 0.0001));
#endif
}

// Coordenadas del ruido en el plano del quad, en metros del mundo. Usa los ejes X e Y del objeto pasados a mundo:
// en un quad tumbado (rotación X = 90) da (x, z), igual que el Swizzle xz; en uno de pie, (x, y). Así la misma
// niebla sirve en el suelo de las salas y de pie entre las capas de fondo de los pasillos.
void NieblaPlaneCoords_float(float3 PositionWS, out float2 Coords)
{
    float3 axisX = normalize(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
    float3 axisY = normalize(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
    Coords = float2(dot(PositionWS, axisX), dot(PositionWS, axisY));
}
