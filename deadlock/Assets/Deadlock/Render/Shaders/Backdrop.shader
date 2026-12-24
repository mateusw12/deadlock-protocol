// Entorno das fases: um material só; a face diz o que é e o desenho sai de conta, sem textura própria.
// uv0: metros a partir do canto de baixo da face. uv3: largura, altura, tipo e semente. Cor do vértice: tinta e fração de janelas acesas.
Shader "Deadlock/Backdrop"
{
    Properties
    {
        [HideInInspector] _BaseMap("Cor", 2D) = "white" {}
        [HideInInspector] _BaseColor("Tinta", Color) = (1,1,1,1)
        [HideInInspector] _Tile("Metros por repetição", Float) = 1
        [HideInInspector] _VertexTint("Tinta na cor do vértice", Range(0,1)) = 1
        [HideInInspector] _Cutoff("Limite do recorte", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SurfaceVert
            #pragma fragment BackdropFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "SurfaceInput.hlsl"
            #include "SurfaceForward.hlsl"
            #include "BackdropLook.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PassVert
            #pragma fragment PassFrag
            #include "SurfaceInput.hlsl"
            #include "SurfacePasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PassVert
            #pragma fragment PassFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define DL_NORMAL_PASS 1
            #include "SurfaceInput.hlsl"
            #include "SurfacePasses.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
