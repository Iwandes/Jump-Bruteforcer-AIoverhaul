namespace Jump_Bruteforcer
{
    /// <summary>
    /// Optional torus wrapping. Each axis is independent.
    /// </summary>
    public static class MapWrap
    {
        public static bool Horizontal { get; set; }
        public static bool Vertical { get; set; }

        public static int WrapX(int x)
        {
            if (!Horizontal) return x;
            int w = Map.WIDTH;
            int r = x % w;
            return r < 0 ? r + w : r;
        }

        public static int WrapY(int y)
        {
            if (!Vertical) return y;
            int h = Map.HEIGHT;
            int r = y % h;
            return r < 0 ? r + h : r;
        }

        public static double WrapY(double y)
        {
            if (!Vertical) return y;
            double h = Map.HEIGHT;
            double r = y % h;
            return r < 0 ? r + h : r;
        }

        public static int DistX(int a, int b)
        {
            int d = Math.Abs(a - b);
            return Horizontal ? Math.Min(d, Map.WIDTH - d) : d;
        }

        public static int DistY(int a, int b)
        {
            int d = Math.Abs(a - b);
            return Vertical ? Math.Min(d, Map.HEIGHT - d) : d;
        }

        public static bool InBounds(int x, int y) =>
            (Horizontal || (uint)x < Map.WIDTH) && (Vertical || (uint)y < Map.HEIGHT);
    }
}
