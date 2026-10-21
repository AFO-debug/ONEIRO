// Aspecto retro estilo PS1 / Signalis: reduce la cantidad de colores y agrega
// tramado ordenado (dithering), el patrón de puntitos de los juegos viejos.
// Se aplica sobre una imagen ya renderizada a baja resolución (RetroPixelFilter).
// Está en Resources para que se incluya en las builds (se carga con Shader.Find).
Shader "Hidden/Oneiro/RetroPixel"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize; // zw = ancho y alto en píxeles
            float _Levels;             // Tonos por canal de color
            float _Dither;             // 0 = sin tramado, 1 = tramado completo

            // Matriz de Bayer 4x4: el patrón clásico del tramado ordenado
            static const float bayer[16] =
            {
                 0.0,  8.0,  2.0, 10.0,
                12.0,  4.0, 14.0,  6.0,
                 3.0, 11.0,  1.0,  9.0,
                15.0,  7.0, 13.0,  5.0
            };

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv);

                // Posición del píxel para elegir su valor en la matriz
                int2 pixel = int2(floor(i.uv * _MainTex_TexelSize.zw));
                int index = (pixel.x % 4) + (pixel.y % 4) * 4;
                float threshold = bayer[index] / 16.0 - 0.5;

                // Empujar un poco cada color antes de redondear crea el patrón de puntitos
                float3 dithered = color.rgb + threshold * _Dither / _Levels;
                color.rgb = floor(dithered * _Levels + 0.5) / _Levels;
                return color;
            }
            ENDCG
        }
    }
}
