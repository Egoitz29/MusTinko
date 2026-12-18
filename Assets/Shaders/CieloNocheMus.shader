// Cielo de noche para lo que se ve por las ventanas y la puerta de la taberna:
// degradado nocturno, estrellas, luna, dos filas de montes y luces de caseríos.
// Todo procedural (sin texturas), barato para móvil.
Shader "MusTinko/CieloNoche"
{
    Properties
    {
        _ColorCenit ("Cielo arriba", Color) = (0.020, 0.028, 0.075, 1)
        _ColorHorizonte ("Cielo en el horizonte", Color) = (0.115, 0.090, 0.140, 1)
        _ColorResplandor ("Resplandor del pueblo", Color) = (0.420, 0.200, 0.080, 1)
        _FuerzaResplandor ("Fuerza del resplandor", Range(0, 2)) = 0.6

        _ColorMontesLejos ("Montes lejanos", Color) = (0.060, 0.058, 0.095, 1)
        _ColorMontesCerca ("Montes cercanos", Color) = (0.022, 0.020, 0.032, 1)
        _ColorSuelo ("Suelo", Color) = (0.014, 0.012, 0.016, 1)

        _ColorLuces ("Luces de caseríos", Color) = (1.000, 0.660, 0.300, 1)
        _CantidadLuces ("Cantidad de luces", Range(0, 0.2)) = 0.045

        _DireccionLuna ("Dirección de la luna", Vector) = (0.45, 0.42, 0.78, 0)
        _ColorLuna ("Luna", Color) = (1.000, 0.950, 0.820, 1)
        _TamanoLuna ("Tamaño de la luna", Range(0.005, 0.08)) = 0.028

        _DensidadEstrellas ("Densidad de estrellas", Range(40, 400)) = 160
        _CantidadEstrellas ("Cantidad de estrellas", Range(0, 0.1)) = 0.03
        _BrilloEstrellas ("Brillo de estrellas", Range(0, 3)) = 1.1

        _Exposicion ("Exposición", Range(0, 3)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            #define PI 3.14159265

            fixed4 _ColorCenit, _ColorHorizonte, _ColorResplandor;
            fixed4 _ColorMontesLejos, _ColorMontesCerca, _ColorSuelo;
            fixed4 _ColorLuces, _ColorLuna;
            float4 _DireccionLuna;
            float _FuerzaResplandor, _CantidadLuces, _TamanoLuna;
            float _DensidadEstrellas, _CantidadEstrellas, _BrilloEstrellas, _Exposicion;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float Azar(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Azar2(float2 p)
            {
                return Azar(float3(p, 17.0));
            }

            // Altura (en seno de la elevación) de la cresta de los montes según el rumbo.
            // Frecuencias enteras para que no haya costura al dar la vuelta.
            float CrestaLejos(float az)
            {
                return 0.100 + 0.040 * sin(az * 2.0 + 0.7) + 0.018 * sin(az * 5.0 + 2.1)
                     + 0.008 * sin(az * 13.0 + 4.3) + 0.004 * sin(az * 29.0 + 1.3);
            }

            float CrestaCerca(float az)
            {
                return 0.045 + 0.028 * sin(az * 3.0 + 4.0) + 0.012 * sin(az * 7.0 + 0.4)
                     + 0.006 * sin(az * 19.0 + 2.9) + 0.003 * sin(az * 41.0 + 5.1);
            }

            float Estrellas(float3 d)
            {
                float3 p = d * _DensidadEstrellas;
                float3 celda = floor(p);
                float h = Azar(celda);

                if (h > _CantidadEstrellas)
                    return 0;

                float3 centro = celda + 0.25 + 0.5 * float3(Azar(celda + 1.7), Azar(celda + 3.1), Azar(celda + 5.3));
                float dist = length(p - centro);
                float brillo = 0.35 + 0.65 * frac(h * 97.0);
                float parpadeo = 0.75 + 0.25 * sin(_Time.y * (1.0 + 3.0 * frac(h * 53.0)) + h * 60.0);
                return smoothstep(0.32, 0.0, dist) * brillo * parpadeo;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                float az = atan2(d.x, d.z);

                // Cielo
                float alto = saturate(y);
                float3 col = lerp(_ColorHorizonte.rgb, _ColorCenit.rgb, pow(alto, 0.45));
                col += _ColorResplandor.rgb * _FuerzaResplandor * exp(-alto * 14.0);

                // Luna con halo
                float3 dirLuna = normalize(_DireccionLuna.xyz);
                float cosL = dot(d, dirLuna);
                float radio = _TamanoLuna;
                float disco = smoothstep(cos(radio * 1.08), cos(radio), cosL);
                float halo = pow(saturate(cosL), 900.0) * 0.35 + pow(saturate(cosL), 60.0) * 0.06;
                col += _ColorLuna.rgb * halo;

                // Estrellas (se apagan cerca del horizonte y junto a la luna)
                float tapaLuna = 1.0 - smoothstep(cos(radio * 6.0), cos(radio * 2.0), cosL);
                col += Estrellas(d) * _BrilloEstrellas * saturate((y - 0.04) * 5.0) * tapaLuna;

                col = lerp(col, _ColorLuna.rgb, disco);

                // Montes lejanos (con algo de neblina) y cercanos
                float cl = CrestaLejos(az);
                float cc = CrestaCerca(az);
                float bordeL = fwidth(y) * 1.5 + 0.0005;
                float enLejos = smoothstep(cl + bordeL, cl - bordeL, y);
                float3 montesLejos = lerp(_ColorMontesLejos.rgb, _ColorHorizonte.rgb, 0.25 * saturate((y - cl + 0.03) / 0.03));
                col = lerp(col, montesLejos, enLejos);

                float enCerca = smoothstep(cc + bordeL, cc - bordeL, y);
                col = lerp(col, _ColorMontesCerca.rgb, enCerca);

                // Luces de caseríos en las laderas
                float2 rejilla = float2(floor((az + PI) / (2.0 * PI) * 420.0), floor(y * 260.0));
                float hl = Azar2(rejilla);
                float2 dentro = frac(float2((az + PI) / (2.0 * PI) * 420.0, y * 260.0)) - 0.5;
                float punto = smoothstep(0.35, 0.05, length(dentro));
                float enLadera = (y < cc - 0.006 && y > cc - 0.05) || (y < cl - 0.006 && y > cl - 0.04 && y > cc + 0.004) ? 1.0 : 0.0;
                float lejania = y > cc ? 0.55 : 1.0;
                col += _ColorLuces.rgb * punto * step(hl, _CantidadLuces) * enLadera * lejania * (0.6 + 0.4 * frac(hl * 41.0));

                // Suelo por debajo del horizonte
                col = lerp(col, _ColorSuelo.rgb, smoothstep(0.0, -0.02, y));

                return fixed4(col * _Exposicion, 1);
            }
            ENDCG
        }
    }

    Fallback Off
}
