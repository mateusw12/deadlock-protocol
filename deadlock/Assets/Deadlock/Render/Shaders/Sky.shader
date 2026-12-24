// Céu por HDRI em retangular: gira, muda de cor com o clima, funde com a neblina no horizonte e acende com o relâmpago.
Shader "Deadlock/Sky"
{
    Properties
    {
        [NoScaleOffset] _Tex("HDRI", 2D) = "grey" {}
        _Exposure("Força", Float) = 1
        _Rotation("Giro (graus)", Float) = 0
        _Cloud("Nublado", Range(0,1)) = 0
        _Haze("Altura da bruma", Range(0,1)) = 0.12
        _HazeAmount("Bruma", Range(0,1)) = 0.6
        _CloudColor("Cor do nublado", Color) = (0.42,0.46,0.5,1)
        _Clamp("Teto do sol na textura", Float) = 60
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DeadlockCommon.hlsl"
            TEXTURE2D(_Tex); SAMPLER(sampler_Tex);
            float _Exposure, _Rotation, _Cloud, _Haze, _HazeAmount, _Clamp; half4 _CloudColor;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float a = _Rotation * PI / 180; float2 r = float2(cos(a) * d.x - sin(a) * d.z, sin(a) * d.x + cos(a) * d.z);
                // Unity espelha x em relação à web: u cresce para o lado oposto.
                float2 uv = float2(0.5 - atan2(r.x, -r.y) * INV_TWO_PI, 0.5 + asin(clamp(d.y, -1, 1)) * INV_PI);
                float2 dx = ddx(uv), dy = ddy(uv); dx.x -= round(dx.x); dy.x -= round(dy.x);
                half3 c = min(SAMPLE_TEXTURE2D_GRAD(_Tex, sampler_Tex, uv, dx, dy).rgb, _Clamp) * _Exposure;
                float2 q = d.xz / max(0.08, d.y + 0.12);
                float n = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, q * 0.05 + _Time.y * 0.0012, 0).r * 0.6 + SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, q * 0.13 + _Time.y * 0.002, 0).g * 0.4;
                half3 cloud = _CloudColor.rgb * _Exposure * (0.55 + 0.9 * n) * lerp(0.8, 1.15, saturate(d.y));
                c = lerp(c, cloud, _Cloud * saturate(0.55 + n));
                // Nuvens baixas, por cima da foto do céu: claras na borda virada para o sol, cinza no miolo.
                if (_DL_Clouds.z > 0.01 && d.y > 0.03)
                {
                    float2 at = _WorldSpaceCameraPos.xz + d.xz / d.y * _DL_Clouds.w; float low = DLCloud(at) * smoothstep(0.05, 0.22, d.y);
                    float back = DLCloud(at + _MainLightPosition.xz * 60.0); half3 lit = half3(0.97, 0.99, 1.03) * max(DLLum(c), DLLum(unity_FogColor.rgb)) * lerp(1.35, 0.95, saturate(back * 0.7 + low * 0.3));
                    c = lerp(c, lit, low * 0.6 * (1 - _Cloud));
                }
                c += _DL_Weather.z * half3(0.75, 0.85, 1.0) * (0.4 + 2.2 * n * n) * 1.6;
                float haze = _HazeAmount * smoothstep(_Haze, -0.02, d.y);
                c = lerp(c, unity_FogColor.rgb * (1 + _DL_Weather.z), haze);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
