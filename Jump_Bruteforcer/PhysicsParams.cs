namespace Jump_Bruteforcer
{
    public static class PhysicsParams
    {
        public const double DefaultGravity = 0.4;
        public const double DefaultMaxVSpeed = 9;
        public const double DefaultReleaseMultiplier = 0.45;
        public const double DefaultFirstJump = 8.5;
        public const double DefaultSecondJump = 7;
        public const int DefaultWalkSpeed = 3;
        public const int DefaultMaxJumps = 2;

        public static double Gravity { get; set; } = DefaultGravity;
        public static double MaxVSpeed { get; set; } = DefaultMaxVSpeed;
        public static double ReleaseMultiplier { get; set; } = DefaultReleaseMultiplier;
        /// <summary>Positive magnitude; applied opposite gravity.</summary>
        public static double FirstJump { get; set; } = DefaultFirstJump;
        /// <summary>Positive magnitude; applied opposite gravity.</summary>
        public static double SecondJump { get; set; } = DefaultSecondJump;
        public static int WalkSpeed { get; set; } = DefaultWalkSpeed;
        /// <summary>Total jump segments from ground. 2 = double jump. 0/1 forbid water jumps. Negative = infinite.</summary>
        public static int MaxJumps { get; set; } = DefaultMaxJumps;

        public static void ResetDefaults()
        {
            Gravity = DefaultGravity;
            MaxVSpeed = DefaultMaxVSpeed;
            ReleaseMultiplier = DefaultReleaseMultiplier;
            FirstJump = DefaultFirstJump;
            SecondJump = DefaultSecondJump;
            WalkSpeed = DefaultWalkSpeed;
            MaxJumps = DefaultMaxJumps;
        }

        public static byte AirJumpsAfterGround()
        {
            if (MaxJumps < 0) return 255;
            return (byte)Math.Max(0, MaxJumps - 1);
        }
    }
}
