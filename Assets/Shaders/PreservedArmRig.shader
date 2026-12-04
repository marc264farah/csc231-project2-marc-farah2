Shader "NEON VEIL/Preserved Arm Rig"
{
    Properties { _MainTex("Original hero artwork",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 position:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            float4 _MainTex_TexelSize;
            Output vert(Input v) { Output o;o.position=TransformObjectToHClip(v.position.xyz);o.uv=v.uv;return o; }
            half4 frag(Output i):SV_Target
            {
                half4 p=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);float2 pixel=i.uv*_MainTex_TexelSize.zw;
                bool optic=pixel.x>245&&pixel.x<345&&pixel.y>370&&pixel.y<480;
                bool arm=pixel.x>290&&pixel.x<415&&pixel.y>310&&pixel.y<395;
                bool belt=pixel.x>130&&pixel.x<285&&pixel.y>170&&pixel.y<350;
                bool cyan=p.g>p.r*1.35&&p.b>p.r*1.35&&p.g>.25;
                bool whiteCore=min(p.r,min(p.g,p.b))>.58&&(pixel.x>415||(pixel.x>350&&pixel.y>395));
                if((cyan||whiteCore)&&!optic&&!arm&&!belt)p.a=0;
                return p*_Color;
            }
            ENDHLSL
        }
    }
}
