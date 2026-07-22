using UnityEngine;

public static class GeoUtil
{
    const float EarthRadiusMetres = 6371000f;

    public static float DistanceMetres(float lat1, float lon1, float lat2, float lon2)
    {
        float dLat = (lat2 - lat1) * Mathf.Deg2Rad;
        float dLon = (lon2 - lon1) * Mathf.Deg2Rad;
        float a = Mathf.Sin(dLat * 0.5f) * Mathf.Sin(dLat * 0.5f) +
                  Mathf.Cos(lat1 * Mathf.Deg2Rad) * Mathf.Cos(lat2 * Mathf.Deg2Rad) *
                  Mathf.Sin(dLon * 0.5f) * Mathf.Sin(dLon * 0.5f);
        float c = 2f * Mathf.Atan2(Mathf.Sqrt(a), Mathf.Sqrt(1f - a));
        return EarthRadiusMetres * c;
    }
}
