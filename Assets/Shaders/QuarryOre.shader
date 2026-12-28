Shader "Penguin/QuarryOre"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ore", 2D) = "white" {}
        _Gem ("Gem", Color) = (1,0.6,0,1)
        _Flash ("Strike", Range(0,1)) = 0
        _Amount ("Recolor", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            sampler2D _MainTex;
            half3 _Gem;
            half _Amount, _Flash;
            Varyings vert(Vertex v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 c = tex2D(_MainTex,i.uv);
                half mask = saturate((c.r-c.b)*5) * saturate((c.r-c.g+0.1)*5);
                half3 gem = _Gem * c.r * (0.48 + c.g) + c.b;
                c.rgb = lerp(c.rgb,gem,mask*_Amount);
                c.rgb = lerp(c.rgb,half3(1,.83,.42),_Flash);
                return c*i.color;
            }
            ENDCG
        }
    }
}