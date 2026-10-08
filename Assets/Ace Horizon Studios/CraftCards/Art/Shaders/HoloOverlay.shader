Shader "CraftCards/UI/HoloOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Mask", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        // A textura do efeito (Noise/Stripes)
        _HoloTex ("Holo Pattern", 2D) = "white" {}
        
        // Propriedades controladas pelo C#
        _HoloOffset ("Offset", Vector) = (0,0,0,0)
        _HoloTiling ("Tiling", Vector) = (1,1,0,0)
        _Brightness ("Brightness", Float) = 1.5
        _Scanlines ("Scanlines", Float) = 0
        _RimStrength ("Rim Strength", Float) = 0
        
        // Stencil obrigatório para UI
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        // Additive Blend (Luz)
        Blend SrcAlpha One
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            
            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };
            
            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };
            
            sampler2D _MainTex;
            sampler2D _HoloTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _HoloOffset;
            float4 _HoloTiling;
            float _Brightness;
            float _Scanlines;
            float _RimStrength;
            
            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {
                // 1. A Máscara (O formato da carta)
                // Vem do componente Image (Sprite branco ou silhueta)
                half4 mask = tex2D(_MainTex, i.texcoord);
                
                // 2. Cálculo da UV do Holograma
                // Aplicamos Tiling e Offset aqui no Fragment para precisão suave
                float2 holoUV = i.texcoord * _HoloTiling.xy + _HoloOffset.xy;
                
                // 3. O Padrão (A textura de ruído/linhas)
                half4 pattern = tex2D(_HoloTex, holoUV);
                
                // 4. Scanlines (Opcional)
                if (_Scanlines > 0)
                {
                    float scans = sin(i.texcoord.y * _Scanlines * 30.0 + _Time.y) * 0.5 + 0.5;
                    pattern.rgb *= lerp(1.0, scans, 0.2); // Efeito sutil
                }
                
                // 5. Cor Final
                // Pattern (Textura) * Mask Alpha (Formato) * Cor do Image (Tint/Rainbow) * Brilho
                half4 result = pattern;
                result.rgb *= i.color.rgb * _Brightness;
                result.a *= mask.a * i.color.a;
                
                // Rim Light (Borda)
                if (_RimStrength > 0)
                {
                    float rim = 1.0 - mask.a; // Inverso do alpha da borda (funciona melhor com sprites soft)
                    // Simplificação para UI: Usa a borda UV
                    float dist = distance(i.texcoord, float2(0.5, 0.5));
                    float rimEffect = smoothstep(0.4, 0.5, dist) * _RimStrength;
                    result.rgb += rimEffect * i.color.rgb;
                }

                // Clipping da UI (ScrollRect)
                #ifdef UNITY_UI_CLIP_RECT
                result.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif
                
                return result;
            }
            ENDCG
        }
    }
}