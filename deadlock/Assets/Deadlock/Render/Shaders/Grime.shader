// Sujeira pousada no chão e na parede: folha única, iluminada como a superfície de baixo. Malhas montadas em Grime.cs.
// uv0: ponto da folha. uv3: opacidade, aspereza. Cor do vértice: tinta.
Shader "Deadlock/Grime"
{
    Properties
    {
        [MainTexture] _BaseMap("Folha", 2D) = "white" {}
        [HideInInspector] _BaseColor("Tinta", Color) = (1,1,1,1)
        [HideInInspector] _Tile("Metros por repetição", Float) = 1
        [HideInInspector] _VertexTint("Tinta na cor do vértice", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-70" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SurfaceVert
            #pragma fragment GrimeFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "SurfaceInput.hlsl"
            #include "SurfaceForward.hlsl"

            half4 GrimeFrag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half alpha = t.a * i.wear.x; clip(alpha - 0.004);
                Look s = (Look)0; s.albedo = t.rgb * i.color.rgb; s.rough = i.wear.y; s.ao = 1; s.alpha = 1; s.normal = normalize(i.normalWS);
                float wet = _DL_Weather.x * DLOpenSky(i.positionWS, s.normal); s.albedo *= lerp(1.0, 0.65, wet); s.rough = lerp(s.rough, min(s.rough, 0.3), wet);
                InputData d; FillInput(i, s.normal, d);
                return half4(MixFog(Lit(d, s), d.fogCoord) * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
