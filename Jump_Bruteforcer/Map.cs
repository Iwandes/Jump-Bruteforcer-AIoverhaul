using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Jump_Bruteforcer
{
    public enum VineDistance
    {
        FAR,
        CORNER,
        EDGE,
        INSIDE
    }
    public enum VineArrayIdx
    {
        VINELEFTFACINGRIGHT,
        VINELEFTFACINGLEFT,
        VINERIGHTFACINGRIGHT,
        VINERIGHTFACINGLEFT,
    }
    public class Map
    {
        private readonly ImmutableArray<Object> Objects;
        public ImageSource Bmp { get; private set; }
        public CollisionMap CollisionMap { get; private set; }
        public const int WIDTH = 801, HEIGHT = 609;
        public bool hasPlayerStart { get; init; } = false;
        public (int, int) PlayerStart { get; init; }
        public bool hasWarp { get; init; } = false;
        public (int, int) Warp { get; init; }



        public Map(List<Object> objects)
        {
            List<Object> platforms = [];
            foreach (Object obj in objects) {
                if (obj.ObjectType == ObjectType.PlayerStart) {
                    var cfg = HitboxConfig.Current;
                    PlayerStart = (obj.X + cfg.PlayerStartOffsetX, obj.Y + cfg.PlayerStartOffsetY);
                    hasPlayerStart = true;
                }
                if (obj.ObjectType == ObjectType.Warp)
                {
                    var cfg = HitboxConfig.Current;
                    Warp = (obj.X + cfg.WarpOffsetX, obj.Y + cfg.WarpOffsetY);
                    hasWarp = true;
                }
                if (obj.ObjectType == ObjectType.Platform)
                {
                    platforms.Add(obj);
                }
            }
            objects.Sort(Comparer<Object>.Create((o1, o2) => o1.CollisionType.CompareTo(o2.CollisionType)));
            Objects = [.. objects];
            RebuildCollision();
        }

        public readonly record struct CollisionBuild(CollisionMap Map, byte[] ImageBytes);

        public CollisionBuild BuildCollisionOffThread()
        {
            (var cmap, var vines) = GenerateCollisionMap();
            var platforms = Objects.Where(o => o.ObjectType == ObjectType.Platform).ToList();
            var collision = new CollisionMap(cmap, platforms, vines);
            return new CollisionBuild(collision, RenderCollisionBmp(collision));
        }

        public void ApplyCollisionBuild(CollisionBuild build)
        {
            CollisionMap = build.Map;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(build.ImageBytes);
            image.EndInit();
            image.Freeze();
            Bmp = image;
        }

        public void RebuildCollision()
        {
            ApplyCollisionBuild(BuildCollisionOffThread());
        }

        static readonly List<(CollisionType, Color)> CollisionTypeColors = new()
        {
            {(CollisionType.Solid, Color.FromRgb(0, 0, 0))},
            {(CollisionType.Killer, Color.FromRgb(255, 0, 0))},
            {(CollisionType.Warp, Color.FromRgb(0, 255, 0))},
            {(CollisionType.Platform, Color.FromRgb(81, 43, 0))},
            {(CollisionType.Water1, Color.FromRgb(0, 0, 255))},
            {(CollisionType.Water2, Color.FromRgb(0, 127, 255))},
            {(CollisionType.Water3, Color.FromRgb(0, 255, 255))},
            {(CollisionType.CatharsisWater, Color.FromRgb(195, 195, 195))},
            {(CollisionType.GravityArrowUp, Color.FromRgb(255, 128, 128))},
            {(CollisionType.GravityArrowDown, Color.FromRgb(138, 228, 255))},
        };
        private static byte[] RenderCollisionBmp(CollisionMap collisionMap)
        {
            using var bitmap = new System.Drawing.Bitmap(WIDTH, HEIGHT);
            for (int y = 0; y < HEIGHT; y++)
            {
                for (int x = 0; x < WIDTH; x++)
                {
                    CollisionType type = collisionMap.Collision[x, y];
                    int colors = 0;
                    int r = 0, g = 0, b = 0;
                    foreach ((CollisionType t, Color c) in CollisionTypeColors)
                    {
                        if (type.HasFlag(t))
                        {
                            colors++;
                            r += c.R;
                            g += c.G;
                            b += c.B;
                        }
                    }
                    if (collisionMap.GetVineDistance(x, y, ObjectType.VineLeft, true) == VineDistance.INSIDE)
                    {
                        colors++;
                        g += 195;
                    }
                    if (collisionMap.GetVineDistance(x, y, ObjectType.VineRight, true) == VineDistance.INSIDE)
                    {
                        colors++;
                        g += 195;
                    }
                    if (colors == 0)
                        r = g = b = 255;
                    else
                    {
                        r /= colors;
                        g /= colors;
                        b /= colors;
                    }
                    bitmap.SetPixel(x, y, System.Drawing.Color.FromArgb(255, r, g, b));
                }
            }
            using var ms = new MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
            return ms.ToArray();
        }

        private BitmapImage GenerateCollisionImage()
        {
            var bytes = RenderCollisionBmp(CollisionMap);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(bytes);
            image.EndInit();
            image.Freeze();
            return image;
        }

        private (CollisionType[,], VineDistance[,,]) GenerateCollisionMap()
        {

            var query = from o in Objects
                         where o.CollisionType != CollisionType.None
                         where toHitbox.ContainsKey(o.ObjectType)
                         let hitbox = toHitbox[o.ObjectType]
                         from coords in hitbox
                         let rawX = o.X + coords.x
                         let rawY = o.Y + coords.y
                         let x = MapWrap.Horizontal ? MapWrap.WrapX(rawX) : rawX
                         let y = MapWrap.Vertical ? MapWrap.WrapY(rawY) : rawY
                         where (uint)x < WIDTH && (uint)y < HEIGHT
                         group new { x, y, o } by (x, y) into pixel
                         select pixel;
            var collision = new CollisionType[WIDTH, HEIGHT];
            for (int i = 0; i < WIDTH; i++)
            {
                for (int j = 0; j < HEIGHT; j++)
                {
                    collision[i, j] = CollisionType.None;
                }
            }
            var comparer = Comparer<CollisionType>.Create((a, b) => b.CompareTo(a));
            foreach (var pixel in query)
            {
                collision[pixel.Key.x, pixel.Key.y] = (from o in pixel select o.o.CollisionType).Aggregate((a, b) => a | b);
            }

            //vine distance matrix
            var vineDistances = new VineDistance[WIDTH, HEIGHT, Enum.GetNames(typeof(VineArrayIdx)).Length];
            var query2 = from o in Objects
                         where o.ObjectType == ObjectType.VineLeft || o.ObjectType == ObjectType.VineRight
                         select o;
            foreach (Object vine in query2)
            {
                if (vine.ObjectType == ObjectType.VineRight)
                {
                    vineDistanceHelper(vineDistances, VineArrayIdx.VINERIGHTFACINGRIGHT, vine, 0, 0);
                    vineDistanceHelper(vineDistances, VineArrayIdx.VINERIGHTFACINGLEFT, vine, 0, 2);
                }
                else
                {
                    vineDistanceHelper(vineDistances, VineArrayIdx.VINELEFTFACINGRIGHT, vine, 18, 0);
                    vineDistanceHelper(vineDistances, VineArrayIdx.VINELEFTFACINGLEFT, vine, 18, 2);
                }
            }

            return (collision, vineDistances);

            static void vineDistanceArrayHelper(VineDistance[,,] vineDistances, VineArrayIdx idx, int x, int y, VineDistance distance)
            {
                if (MapWrap.Horizontal) x = MapWrap.WrapX(x);
                if (MapWrap.Vertical) y = MapWrap.WrapY(y);
                if ((uint)x < WIDTH && (uint)y < HEIGHT)
                    vineDistances[x, y, (int)idx] = (VineDistance)Math.Max((byte)distance, (byte)vineDistances[x, y, (int)idx]);
            }

            static void vineDistanceHelper(VineDistance[,,] vineDistance, VineArrayIdx idx, Object vine, int offset, int bbox_extension)
            {
                vineDistanceArrayHelper(vineDistance, idx, vine.X - 6 + offset, vine.Y - 9, VineDistance.CORNER);
                vineDistanceArrayHelper(vineDistance, idx, vine.X - 6 + offset, vine.Y + 44, VineDistance.CORNER);
                vineDistanceArrayHelper(vineDistance, idx, vine.X + 19 + offset + bbox_extension, vine.Y - 9, VineDistance.CORNER);
                vineDistanceArrayHelper(vineDistance, idx, vine.X + 19 + offset + bbox_extension, vine.Y + 44, VineDistance.CORNER);
                foreach (int x in Enumerable.Range(-5 + offset, 24 + bbox_extension))
                {
                    vineDistanceArrayHelper(vineDistance, idx, vine.X + x, vine.Y - 9, VineDistance.EDGE);
                    vineDistanceArrayHelper(vineDistance, idx, vine.X + x, vine.Y + 44, VineDistance.EDGE);
                }
                foreach (int y in Enumerable.Range(-8, 52))
                {
                    vineDistanceArrayHelper(vineDistance, idx, vine.X - 6 + offset, vine.Y + y, VineDistance.EDGE);
                    vineDistanceArrayHelper(vineDistance, idx, vine.X + 19 + offset + bbox_extension, vine.Y + y, VineDistance.EDGE);
                }
                var query3 = from x in Enumerable.Range(-5 + offset, 24 + bbox_extension)
                             from y in Enumerable.Range(-8, 52)
                             select (x, y);
                foreach ((int x, int y) in query3)
                {
                    vineDistanceArrayHelper(vineDistance, idx, vine.X + x, vine.Y + y, VineDistance.INSIDE);
                }
            }
        }



        public override string ToString()
        {
            StringBuilder sb = new();

            sb.Append($"\nObjects ({Objects.Length}):");

            foreach (Object o in Objects)
            {
                sb.AppendLine(o.ToString());
            }

            return sb.ToString();
        }

        private static Dictionary<ObjectType, HashSet<(int x, int y)>> toHitbox = new();

        // intialize hitboxes, this happens exactly once when the first map gets loaded
        static Map()
        {
            ReloadHitboxes();
        }

        public static void ReloadHitboxes()
        {
            // pixel offsets relative to the player origin, requires the player hitbox image to be present
            string playerPath = @"hitboxes/player.png";
            if (!File.Exists(playerPath))
                return;

            HashSet<(int x, int y)> PlayerHitboxDilationOffsets = GetPlayerHitbox(new System.Drawing.Bitmap(playerPath));

            var newHitboxes = new Dictionary<ObjectType, HashSet<(int x, int y)>>();
            foreach (string e in Enum.GetNames(typeof(ObjectType)))
            {
                string path = $@"hitboxes/{e.ToLower()}.png";

                // skip nonexistant sprites since this includes types like Unknown, Player, Save, ...
                if (!File.Exists(path))
                {
                    continue;
                }

                ObjectType o = (ObjectType)Enum.Parse(typeof(ObjectType), e);

                // load sprite and generate the dilated hitbox
                using System.Drawing.Bitmap img = new System.Drawing.Bitmap(path);
                newHitboxes.Add(o, GetDilatedHitbox(PlayerHitboxDilationOffsets, img));
            }
            toHitbox = newHitboxes;
        }

        public static string[] GetHitboxFileNames()
        {
            string dir = "hitboxes";
            if (!Directory.Exists(dir))
                return Array.Empty<string>();
            return Directory.GetFiles(dir, "*.png")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(n => n != null)
                .Select(n => n!)
                .OrderBy(n => n)
                .ToArray();
        }

        private static HashSet<(int x, int y)> GetPlayerHitbox(System.Drawing.Bitmap img)
        {
            HashSet<(int x, int y)> hitbox = [];

            for (int y = 0; y < img.Height; y++)
            {
                for (int x = 0; x < img.Width; x++)
                {
                    // TODO: alpha tolerance per object?
                    if (img.GetPixel(x, y).A == 0)
                    {
                        continue;
                    }

                    // TODO: dynamic object origins
                    var cfg = HitboxConfig.Current;
                    (int x, int y) dilationOffset = (cfg.PlayerOriginX - x, cfg.PlayerOriginY - y);
                    hitbox.Add(dilationOffset);
                }
            }

            return hitbox;
        }

        // Player origin is now loaded from HitboxConfig
        // const int PLAYER_ORIGIN_X = 17, PLAYER_ORIGIN_Y = 23;
        private static HashSet<(int x, int y)> GetDilatedHitbox(HashSet<(int x, int y)> playerHitbox, System.Drawing.Bitmap otherHitbox)
        {
            HashSet<(int, int)> DilatedObjectHitbox = [];

            for (int x = 0; x < otherHitbox.Width; x++)
            {
                for (int y = 0; y < otherHitbox.Height; y++)
                {
                    // TODO: alpha tolerance per object?
                    if (otherHitbox.GetPixel(x, y).A == 0)
                    {
                        continue;
                    }

                    foreach ((int xOffset, int yOffset) in playerHitbox)
                    {
                        DilatedObjectHitbox.Add((x + xOffset, y + yOffset));
                    }
                }
            }

            return DilatedObjectHitbox;
        }
    }
}
