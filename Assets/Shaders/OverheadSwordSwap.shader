Shader "NEON VEIL/Overhead Sword Swap"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties. They're here so that materials using this shader can gracefully fallback to the legacy sprite shader.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
          
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _FrameOrigin;float4 _BladeOrigin;float4 _BladeAxis;float _UpperBlade;
            CBUFFER_END
            float4 _MainTex_TexelSize;

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 painted=CommonUnlitFragment(input,half4(1,1,1,1));
                float2 pixel=input.uv*_MainTex_TexelSize.zw-_FrameOrigin.xy;
                float2 offset=pixel-_BladeOrigin.xy;
                float along=dot(offset,_BladeAxis.xy);
                float across=abs(offset.x*_BladeAxis.y-offset.y*_BladeAxis.x);
                bool oldBlade=along>4&&across<42;
                if(_UpperBlade>.5&&pixel.y<_BladeOrigin.y-8)oldBlade=false;
                bool cyan=painted.g>painted.r*1.35&&painted.b>painted.r*1.35&&painted.g>.25;
                bool whiteCore=min(painted.r,min(painted.g,painted.b))>.58;
                if(oldBlade&&(cyan||whiteCore))painted.a=0;
                return painted*input.color;
            }
            ENDHLSL
        }
    }
}
