// Contorno de pantalla para ObjectOutline (Code/Presentation/Vfx). No se asigna a mano a ningún material:
// lo usa ObjectOutlinePass en dos pasos.
//  0 Mask:      pinta la silueta de cada objeto en una textura aparte. RGB = color del contorno,
//               A = grosor en píxeles a 1080p / OUTLINE_WIDTH_SCALE (0 = vacío). Guarda también su profundidad.
//  1 Composite: a pantalla completa. Cada píxel fuera de una silueta busca la más cercana dentro de su grosor
//               y se mezcla con su color. El borde exterior se suaviza medio píxel. Donde otra cosa está delante del
//               objeto (el niño, un mueble), no hay contorno.
Shader "Hidden/Balatruc/ObjectOutline"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        Pass
        {
            Name "Mask"
            // Contra su propia profundidad, no contra la de la escena: la silueta sale entera y lo tapado se quita en
            // Composite. Así no aparece un contorno falso en el borde de lo que lo tapa.
            ZTest LEqual
            ZWrite On
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Global: ObjectOutlinePass la cambia antes de pintar cada objeto (ya en espacio lineal).
            float4 _OutlineMaskValue;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return _OutlineMaskValue;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Composite"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // Igual que ObjectOutline.WidthScale en C#.
            #define OUTLINE_WIDTH_SCALE 64.0

            // Grosor máximo entre los contornos visibles, ya en píxeles de esta cámara. Limita la búsqueda.
            float _OutlineMaxWidth;
            // Píxeles reales por píxel de diseño (alto de la cámara / 1080).
            float _OutlinePixelScale;
            // Profundidad de las siluetas, y 1 si hay profundidad de la escena con la que compararla.
            TEXTURE2D_X_FLOAT(_OutlineMaskDepth);
            float _OutlineOcclusion;

            // Margen al comparar distancias a la cámara: lo que toca el objeto (el suelo, la pared) no lo tapa.
            #define OCCLUSION_MARGIN 0.98

            half4 Frag(Varyings input) : SV_Target
            {
                // Se lee la máscara por píxel, no por UV: la máscara y la pantalla se pintan con las mismas
                // matrices, así que el píxel (x, y) es el mismo en las dos aunque una esté volteada.
                int2 pixel = int2(input.positionCS.xy);
                int2 maxPixel = int2(_ScreenSize.xy) - 1;

                // Dentro de una silueta no hay contorno: el objeto se ve tal cual.
                if (LOAD_TEXTURE2D_X(_BlitTexture, pixel).a > 0.0) discard;

                int radius = (int)ceil(_OutlineMaxWidth);
                float radiusSq = (radius + 0.5) * (radius + 0.5);
                float sceneDistance = LinearEyeDepth(LoadSceneDepth(pixel), _ZBufferParams);
                float bestCover = -1.0;
                half3 color = 0;

                [loop]
                for (int y = -radius; y <= radius; y++)
                {
                    [loop]
                    for (int x = -radius; x <= radius; x++)
                    {
                        float distSq = x * x + y * y;
                        if (distSq > radiusSq) continue;

                        int2 neighbour = clamp(pixel + int2(x, y), int2(0, 0), maxPixel);
                        half4 mask = LOAD_TEXTURE2D_X(_BlitTexture, neighbour);
                        if (mask.a <= 0.0) continue;

                        float distance = LinearEyeDepth(LOAD_TEXTURE2D_X(_OutlineMaskDepth, neighbour).r, _ZBufferParams);
                        if (_OutlineOcclusion > 0.5 && sceneDistance < distance * OCCLUSION_MARGIN) continue;

                        // Cuánto entra este píxel en el contorno de ese objeto: > 0 dentro, < 0 fuera.
                        float cover = mask.a * OUTLINE_WIDTH_SCALE * _OutlinePixelScale - sqrt(distSq);
                        if (cover > bestCover)
                        {
                            bestCover = cover;
                            color = mask.rgb;
                        }
                    }
                }

                float alpha = saturate(bestCover + 0.5);
                if (alpha <= 0.0) discard;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
