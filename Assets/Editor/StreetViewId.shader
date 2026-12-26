// Paints an object in one exact color, only used by StreetView in the editor
Shader "Hidden/StreetViewId"
{
    Properties { _Id ("Id", Vector) = (0, 0, 0, 1) }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Id;
            float4 vert(float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            float4 frag() : SV_Target { return _Id; }
            ENDHLSL
        }
    }
}
