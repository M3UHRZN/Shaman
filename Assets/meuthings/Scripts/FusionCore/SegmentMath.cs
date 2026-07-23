using System;

namespace Shaman.FusionCore
{
    public static class SegmentMath
    {
        private const float EPSILON = 0.00001f;

        public static float PointToSegmentDistanceSquared(
            float px, float pz, float ax, float az, float bx, float bz)
        {
            float abx = bx - ax;
            float abz = bz - az;
            float lengthSq = abx * abx + abz * abz;
            if (lengthSq <= EPSILON)
            {
                float dx = px - ax;
                float dz = pz - az;
                return dx * dx + dz * dz;
            }

            float t = ((px - ax) * abx + (pz - az) * abz) / lengthSq;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            float qx = ax + abx * t;
            float qz = az + abz * t;
            float qdx = px - qx;
            float qdz = pz - qz;
            return qdx * qdx + qdz * qdz;
        }

        public static float SegmentToSegmentDistanceSquared(
            float ax, float az, float bx, float bz,
            float cx, float cz, float dx, float dz)
        {
            if (Intersects(ax, az, bx, bz, cx, cz, dx, dz)) return 0f;
            return Math.Min(
                Math.Min(PointToSegmentDistanceSquared(ax, az, cx, cz, dx, dz),
                         PointToSegmentDistanceSquared(bx, bz, cx, cz, dx, dz)),
                Math.Min(PointToSegmentDistanceSquared(cx, cz, ax, az, bx, bz),
                         PointToSegmentDistanceSquared(dx, dz, ax, az, bx, bz)));
        }

        private static bool Intersects(float ax, float az, float bx, float bz,
            float cx, float cz, float dx, float dz)
        {
            float o1 = Orientation(ax, az, bx, bz, cx, cz);
            float o2 = Orientation(ax, az, bx, bz, dx, dz);
            float o3 = Orientation(cx, cz, dx, dz, ax, az);
            float o4 = Orientation(cx, cz, dx, dz, bx, bz);
            if (((o1 > EPSILON && o2 < -EPSILON) || (o1 < -EPSILON && o2 > EPSILON)) &&
                ((o3 > EPSILON && o4 < -EPSILON) || (o3 < -EPSILON && o4 > EPSILON)))
                return true;

            return (Math.Abs(o1) <= EPSILON && OnSegment(ax, az, bx, bz, cx, cz)) ||
                   (Math.Abs(o2) <= EPSILON && OnSegment(ax, az, bx, bz, dx, dz)) ||
                   (Math.Abs(o3) <= EPSILON && OnSegment(cx, cz, dx, dz, ax, az)) ||
                   (Math.Abs(o4) <= EPSILON && OnSegment(cx, cz, dx, dz, bx, bz));
        }

        private static float Orientation(float ax, float az, float bx, float bz, float px, float pz)
            => (bx - ax) * (pz - az) - (bz - az) * (px - ax);

        private static bool OnSegment(float ax, float az, float bx, float bz, float px, float pz)
            => px >= Math.Min(ax, bx) - EPSILON && px <= Math.Max(ax, bx) + EPSILON &&
               pz >= Math.Min(az, bz) - EPSILON && pz <= Math.Max(az, bz) + EPSILON;
    }
}
