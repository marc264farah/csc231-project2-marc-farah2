Shader "NEON VEIL/Player Palette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _PaletteSource ("Source armor q15 / q50 / q85 / strength", Vector) = (.15,.28,.45,1)
        _PaletteTarget ("Idle armor q15 / q50 / q85", Vector) = (.12,.23,.40,1)
        _ClothTint ("Cloth RGB correction / strength", Vector) = (1,1,1,1)
        _NeutralRange ("Neutral chroma feather", Vector) = (.035,.14,0,0)
        [HideInInspector] _PaletteHeadRect ("Protected head UV bounds", Vector) = (0,0,0,0)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; UNITY_SKINNED_VERTEX_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _PaletteSource, _PaletteTarget, _ClothTint, _NeutralRange, _PaletteHeadRect;
            CBUFFER_END
            float4 _MainTex_TexelSize;

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            float ArmorTone(float luminance)
            {
                float3 source = _PaletteSource.xyz;
                float3 target = _PaletteTarget.xyz;
                if (luminance < source.x) return luminance * target.x / max(source.x,.0001);
                if (luminance < source.y) return lerp(target.x,target.y,saturate((luminance-source.x)/max(source.y-source.x,.0001)));
                if (luminance < source.z) return lerp(target.y,target.z,saturate((luminance-source.y)/max(source.z-source.y,.0001)));
                return lerp(target.z,1,saturate((luminance-source.z)/max(1-source.z,.0001)));
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 painted = CommonUnlitFragment(input,half4(1,1,1,1));
                float3 rgb = painted.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToSRGB(rgb);
                #endif
                float maximum = max(rgb.r,max(rgb.g,rgb.b));
                float minimum = min(rgb.r,min(rgb.g,rgb.b));
                float chroma = maximum-minimum;
                float luminance = dot(rgb,float3(.2126,.7152,.0722));
                float2 feather = _MainTex_TexelSize.xy * 2;
                float2 enter = smoothstep(_PaletteHeadRect.xy-feather,_PaletteHeadRect.xy+feather,input.uv);
                float2 leave = 1-smoothstep(_PaletteHeadRect.zw-feather,_PaletteHeadRect.zw+feather,input.uv);
                float head = enter.x*enter.y*leave.x*leave.y;
                float blue = smoothstep(.04,.14,rgb.b-rgb.r);
                float cyan = smoothstep(.04,.14,min(rgb.b,rgb.g)-rgb.r);
                float gold = smoothstep(.04,.14,min(rgb.r,rgb.g)-rgb.b);
                float protectedColor = max(head,max(gold,max(blue,cyan)));
                float cloth = smoothstep(.02,.11,rgb.r-rgb.g) * smoothstep(.01,.065,rgb.b-rgb.g)
                    * (1-smoothstep(.18,.38,rgb.r-rgb.b)) * (1-head);
                float neutral = (1-smoothstep(_NeutralRange.x,_NeutralRange.y,chroma))
                    * (1-protectedColor) * (1-cloth) * _PaletteSource.w;
                float mapped = ArmorTone(luminance);
                rgb = lerp(rgb,rgb * mapped/max(luminance,.0001),saturate(neutral));
                rgb = lerp(rgb,rgb * _ClothTint.rgb,saturate(cloth*_ClothTint.a));
                rgb = saturate(rgb);
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = SRGBToLinear(rgb);
                #endif
                painted.rgb = rgb;
                // All action tints/fades remain after the palette operation. Alpha is never graded.
                return painted * input.color;
            }
            ENDHLSL
        }
    }
}
