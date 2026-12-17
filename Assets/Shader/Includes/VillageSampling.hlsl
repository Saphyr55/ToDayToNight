#ifndef VILLAGE_SAMPLING_INCLUDED
#define VILLAGE_SAMPLING_INCLUDED

// Convert a unit direction to an equirectangular panorama. The horizon is halfway up.
float2 PanoramaUV(float3 directionWS)
{
    float longitude = atan2(directionWS.z, directionWS.x);
    float latitude = asin(clamp(directionWS.y, -1.0, 1.0));
    return float2(0.5 - longitude / (2.0 * PI), 0.5 + latitude / PI);
}

// Keep the hash in float precision so nearby cells retain distinct grain and wave patterns.
float HashCell(float2 cell)
{
    const float3 hashScale = float3(0.1031, 0.1030, 0.0973);
    const float hashOffset = 33.33;
    float3 seed = frac(cell.xyx * hashScale);
    seed += dot(seed, seed.yzx + hashOffset);
    return frac((seed.x + seed.y) * seed.z);
}

#endif
