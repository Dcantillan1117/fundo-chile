// Cielo degradado con sol suave, para el fondo del juego.
Shader "FundoChile/Sky"
{
    Properties
    {
        _Top ("Arriba", Color) = (0.20,0.45,0.85,1)
        _Horizon ("Horizonte", Color) = (0.98,0.78,0.55,1)
        _Bottom ("Abajo", Color) = (0.35,0.42,0.38,1)
        _SunDir ("Dirección del sol", Vector) = (0.3,0.25,0.9,0)
        _SunColor ("Color del sol", Color) = (1,0.9,0.7,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Horizon, _Bottom, _SunColor;
            float4 _SunDir;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                fixed3 c = h > 0 ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(h * 1.6), 0.6))
                                 : lerp(_Horizon.rgb, _Bottom.rgb, saturate(-h * 4));
                float sun = saturate(dot(d, normalize(_SunDir.xyz)));
                c += _SunColor.rgb * (pow(sun, 600) * 4 + pow(sun, 12) * 0.35);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
