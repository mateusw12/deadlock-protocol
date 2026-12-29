// Gerado uma vez a partir do mesmo molde de Surface e Foliage; pode editar à mão.
Shader "Deadlock/Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Cor", 2D) = "white" {}
        [MainColor] _BaseColor("Tinta", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Força da normal", Float) = 1
        _MetallicGlossMap("Máscara: R metal, G oclusão, B altura, A lisura", 2D) = "white" {}
        _OcclusionMap("Oclusão (só URP Lit)", 2D) = "white" {}
        _Metallic("Metal sem máscara", Range(0,1)) = 0
        _Smoothness("Lisura sem máscara", Range(0,1)) = 0.3
        _RoughScale("Multiplica a aspereza", Range(0,2)) = 1
        _MetalScale("Multiplica o metal", Range(0,2)) = 1
        _OcclusionStrength("Oclusão", Range(0,1)) = 1
        [HDR] _EmissionColor("Emissão", Color) = (0,0,0,1)
        _EmissionMap("Mapa de emissão", 2D) = "white" {}
        _Flicker("Falha da luz emissiva", Range(0,1)) = 0
        _Tile("Metros por repetição", Float) = 1
        [Toggle(_WORLDUV)] _WorldUV("UV pela posição no mundo", Float) = 0
        [Toggle(_BREAKUP)] _Breakup("Quebrar repetição", Float) = 0
        _Wear("Desgaste: manchas, sujeira, quinas, metal nu", Vector) = (0,0,0,0)
        [Enum(Altura,0,Face,1,Cor,2)] _WearMode("Origem do desgaste", Float) = 0
        _VertexTint("Tinta na cor do vértice", Range(0,1)) = 0
        _Rust("Ferrugem sobre a tinta", Range(0,1)) = 0
        _GrimeHeight("Altura da sujeira", Float) = 1
        _Relief("Relevo: fundura (m), sujeira pela altura, normal de detalhe, livre", Vector) = (0,0,0,0)
        _Frost("Neve pousada em pedra e tronco: quanto, e quanto da cor vai para o cinza frio", Vector) = (0,0,0,0)
        _WetResponse("Resposta à chuva", Range(0,1)) = 1
        _Puddles("Poças", Range(0,1)) = 0
        [Toggle(_SNOW)] _Snow("Neve: relevo do vento, brilho e luz atravessando", Float) = 0
        _Burn("Queimado", Range(0,1)) = 0
        _WindAmount("Vento", Range(0,2)) = 0
        _Translucency("Luz atravessando", Range(0,2)) = 1
        [ToggleUI] _LeafCard("Folha: mesma normal dos dois lados", Float) = 1
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Recorte", Float) = 0
        _Cutoff("Limite do recorte", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face oculta", Float) = 2
        [HideInInspector][NoScaleOffset]unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }
        LOD 300
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SurfaceVert
            #pragma fragment SurfaceFrag
            // Recursos de material em dynamic_branch: cada um deles como variante multiplicava o passe (horas de compilação) e
            // o Paint liga _WEAR_FACE em material copiado, combinação que a build não teria. Só o recorte é variante (teste de profundidade cedo).
            #pragma dynamic_branch_local _NORMALMAP
            #pragma dynamic_branch_local _METALLICSPECGLOSSMAP
            #pragma dynamic_branch_local _EMISSION
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma dynamic_branch_local _WORLDUV
            #pragma dynamic_branch_local _BREAKUP
            #pragma dynamic_branch_local _SNOW
            #pragma dynamic_branch_local _ _WEAR_FACE _WEAR_COLOR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ DL_MED DL_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            // Sem LOD_FADE_CROSSFADE: só as árvores esmaecem, e usam Deadlock/Foliage. LODGroup em CrossFade com este shader pede a linha de volta.
            #pragma dynamic_branch _ FOG_LINEAR // o jogo só usa névoa linear (Weather)
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "SurfaceInput.hlsl"
            #include "SurfaceForward.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PassVert
            #pragma fragment PassFrag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define DL_SHADOW 1
            #include "SurfaceInput.hlsl"
            #include "SurfacePasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PassVert
            #pragma fragment PassFrag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "SurfaceInput.hlsl"
            #include "SurfacePasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PassVert
            #pragma fragment PassFrag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define DL_NORMAL_PASS 1
            #include "SurfaceInput.hlsl"
            #include "SurfacePasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            ColorMask RG
            Cull[_Cull]
            HLSLPROGRAM
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "SurfaceInput.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MetaVert
            #pragma fragment MetaFrag
            #pragma shader_feature EDITOR_VISUALIZATION
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _WORLDUV
            #include "SurfaceInput.hlsl"
            #include "SurfaceMeta.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
    CustomEditor "Deadlock.Editor.SurfaceGUI"
}
