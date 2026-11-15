#ifndef CLOUD_TEXTURE_INCLUDED
#define CLOUD_TEXTURE_INCLUDED

// 雲の板と立体の雲が共通で読む、端がつながる雲模様の画像（R: 大きな塊、G: 細かい模様）。
// 共通のサンプラー0は補間しない設定で画素が四角く見えるため、隣の4画素を端で折り返して読み、ここで滑らかに混ぜる。
Texture2D cloudTexture : register(t0);

// UV（1で画像1枚）の位置の模様を、隣り合う4画素の線形補間で返す。
// UVを先に0から1へ折り返して常に正の画素位置で計算し、右と下の隣は画像の端で反対側へ回す。
float4 SampleCloud(float2 uv) {

    uint width, height;
    cloudTexture.GetDimensions(width, height);
    uint2 size = uint2(width, height);
    float2 texel = frac(uv) * float2(size) - 0.5f + float2(size);
    float2 cell = floor(texel);
    uint2 base = (uint2)cell;
    float2 weight = texel - cell;
    float4 a = cloudTexture.Load(int3(base % size, 0));
    float4 b = cloudTexture.Load(int3((base + uint2(1, 0)) % size, 0));
    float4 c = cloudTexture.Load(int3((base + uint2(0, 1)) % size, 0));
    float4 d = cloudTexture.Load(int3((base + uint2(1, 1)) % size, 0));
    return lerp(lerp(a, b, weight.x), lerp(c, d, weight.x), weight.y);

}

#endif
