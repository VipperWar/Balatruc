// Devuelve 0 donde la niebla toca la geometría y 1 a partir de 'fadeDistance'.
// Funciona con cámara ortográfica y con cámara en perspectiva.
// La distancia se mide en perpendicular al plano de la niebla (no a lo largo de la mirada): una capa tumbada a
// 0,15 m del suelo está a 0,15 m de él vea la cámara desde arriba, inclinada o de lado. Antes se medía a lo largo de
// la mirada (h / sen(inclinación)) y, con las cámaras desde arriba del juego, las capas bajas casi desaparecían.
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

    // Rayo de la cámara a este fragmento: en ortográfica todos son paralelos a la mirada.
    float3 camForward = -UNITY_MATRIX_V[2].xyz;
    float3 rayDir = unity_OrthoParams.w == 1.0 ? camForward : normalize(PositionWS - _WorldSpaceCameraPos);

    // De la diferencia de profundidad (en el eje de la cámara) a metros a lo largo del rayo...
    float alongRay = (sceneEye - fragEye) / max(dot(rayDir, camForward), 0.0001);
    // ...y de ahí a la distancia en perpendicular al quad (su normal es el eje Z del objeto).
    float3 planeNormal = normalize(float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22));
    float planeDist = alongRay * abs(dot(rayDir, planeNormal));

    Fade = saturate(planeDist / max(FadeDistance, 0.0001));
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

// Máscara de centro: la niebla se aclara hacia el centro del quad y se queda espesa junto a los bordes, para que el
// centro de la isla (por donde se anda) se vea despejado. EdgeDist es la distancia al borde más cercano en UV
// (0 en el borde, 0,5 en el centro). Desde CenterStart hacia dentro baja hasta CenterDensity en 0,2 de UV.
// CenterDensity = 1 no cambia nada (así siguen igual los materiales que no lo usan).
void NieblaCenterMask_float(float EdgeDist, float CenterDensity, float CenterStart, out float Mask)
{
    float t = smoothstep(CenterStart, min(CenterStart + 0.2, 0.5), EdgeDist);
    Mask = lerp(1.0, CenterDensity, t);
}
