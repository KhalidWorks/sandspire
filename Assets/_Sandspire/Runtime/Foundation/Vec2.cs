using System;

namespace Sandspire.Foundation
{
    public readonly struct Vec2
    {
        public float X { get; }
        public float Y { get; }
        public static Vec2 Zero => default;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 vector, float scalar) => new Vec2(vector.X * scalar, vector.Y * scalar);
        public static Vec2 operator *(float scalar, Vec2 vector) => vector * scalar;

        public static float Dot(Vec2 a, Vec2 b) => (float)((double)a.X * b.X + (double)a.Y * b.Y);
        public float LengthSquared => (float)((double)X * X + (double)Y * Y);
        public float Length => (float)Math.Sqrt((double)X * X + (double)Y * Y);

        public Vec2 Normalized
        {
            get
            {
                double length = Math.Sqrt((double)X * X + (double)Y * Y);
                return length == 0 ? Zero : new Vec2((float)(X / length), (float)(Y / length));
            }
        }

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            if (t == 0f) return a;
            if (t == 1f) return b;
            return new Vec2(
                (float)(a.X + ((double)b.X - a.X) * t),
                (float)(a.Y + ((double)b.Y - a.Y) * t));
        }
    }
}
