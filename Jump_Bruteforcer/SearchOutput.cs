using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace Jump_Bruteforcer
{
    internal static class SearchOutput
    {
        /// <summary>
        /// For a given PlayerNode, returns the inputs to get there and the path taken through the game space
        /// For a given PlayerNode, writes to a file the states of all nodes on the path through the game space ending at the current node
        /// </summary>
        /// <returns>a tuple containing the list of inputs and a PointCollection representing the path</returns>
        public static List<PointCollection> LastSegments { get; private set; } = new();

        public static void ClearSegments() => LastSegments = new();

        public static (List<Input> Inputs, PointCollection Points) GetPath(PlayerNode root, int endNode, PathLinkStore pathLinks, CollisionMap collisionMap)
        {
            List<Input> inputs = new List<Input>();
            List<PlayerNode> path = new List<PlayerNode>();
            int currentNodeIndex = endNode;
            Input currentInput;


            while (currentNodeIndex != 0)
            {
                PathLink link = pathLinks[currentNodeIndex];
                currentInput = link.Input;
                inputs.Add(currentInput);
                currentNodeIndex = link.ParentIndex;
            }

            inputs.Reverse();
            PlayerNode curr = root;
            var segments = new List<PointCollection> { new PointCollection() };
            segments[0].Add(DisplayPoint(curr.State));
            path.Add(curr);
            Point prev = DisplayPoint(curr.State);
            foreach (Input input in inputs)
            {
                curr = curr.NewState(input, collisionMap);
                if (curr == null) break;
                Point next = DisplayPoint(curr.State);
                if (Math.Abs(next.X - prev.X) > Map.WIDTH / 2 || Math.Abs(next.Y - prev.Y) > Map.HEIGHT / 2)
                    segments.Add(new PointCollection());
                segments[^1].Add(next);
                prev = next;
                path.Add(curr);
            }
            foreach (var seg in segments) seg.Freeze();
            LastSegments = segments;
            var points = new PointCollection();
            foreach (var seg in segments)
                foreach (var p in seg)
                    points.Add(p);
            string states = string.Join<PlayerNode>("\n", path.ToArray());
            string outputPath = Environment.GetEnvironmentVariable("JUMP_STATE_OUTPUT_DIRECTORY")
                ?? Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Jump Bruteforcer macros");
            Directory.CreateDirectory(outputPath);
            File.WriteAllText(Path.Join(outputPath, $"states.txt"), states);
            points.Freeze();
            return (inputs, points);
        }

        /// <summary>
        /// Under inverted gravity the engine vertically mirrors the player hitbox origin,
        /// so the visual equivalent point is 3 pixels lower than the logical Y.
        /// </summary>
        private static Point DisplayPoint(State state)
        {
            // Match the start marker: use the actual Y, and shift inverted-gravity
            // equivalent points down by 3 so the line sits on the collision point.
            double y = MapWrap.WrapY(state.Y);
            if ((state.Flags & Bools.InvertedGravity) == Bools.InvertedGravity)
                y = MapWrap.WrapY(y + 3);
            return new Point(state.X, y);
        }

        public static string GetInputString(List<Input> inputs)
        {
            if (inputs.Count == 0)
                // return "Frames: 0";
                return "";

            StringBuilder sb = new();

            //sb.AppendLine($"Frames: {inputs.Count}");

            Input PreviousInput = inputs[0];
            int Count = 1;

            for (int i = 1; i < inputs.Count; i++)
            {
                if (inputs[i] == PreviousInput)
                {
                    Count++;
                }
                else
                {
                    sb.AppendLine($"{PreviousInput}{(Count > 1 ? $" x{Count}" : "")}");
                    PreviousInput = inputs[i];
                    Count = 1;
                }
            }

            sb.AppendLine($"{PreviousInput}{(Count > 1 ? $" x{Count}" : "")}");

            return sb.ToString();
        }

        // https://github.com/namelessiw/old-bruteforcer-rewrite-5/blob/40e494137445f5159e853f06a178ca44ba67dda5/Player.cs#L344
        public static string GetVerticalInputString(List<Input> inputs, bool oneframeConvention)
        {
            if (inputs.Count == 0)
            {
                return "";
            }

            StringBuilder sb = new();
            int frame = 0;
            bool released = true; // dependent on starting vspeed to distinguish fixed vspeed jump and walkoff?

            /*
            1f 3p 4f 12p
            3p 3f 3p
            0f+1+1+1 10p
            3f 0p 5f 14p
            */

            foreach (Input input in inputs)
            {
                if ((input & Input.Jump) == Input.Jump)
                {
                    if (frame > 0)
                    {
                        if (released)
                        {
                            sb.Append($" {frame}p");
                        }
                        else
                        {
                            sb.Append($" {(oneframeConvention ? frame + 1 : frame)}f 0p");
                        }
                    }

                    released = false;
                    frame = 0;
                }
                if ((input & Input.Release) == Input.Release)
                {
                    if (released)
                    {
                        sb.Append($"+{frame}");
                    }
                    else
                    {
                        sb.Append($" {(oneframeConvention ? frame + 1 : frame)}f");
                    }

                    released = true;
                    frame = 0;
                }

                frame++;
            }

            if (released)
            {
                sb.Append($" {frame}p");
            }
            else
            {
                sb.Append($" {(oneframeConvention ? frame + 1 : frame)}f");
            }

            return sb.ToString().Trim();
        }
        public static string GetHorizontalInputString(List<Input> inputs)
        {
            if (inputs.Count == 0)
            {
                return "";
            }

            StringBuilder sb = new();
            int frame = 0;

            /*
            1l 1p 1r 1lr
            */

            Input lastInput = inputs[0] & (Input.Left | Input.Right);

            foreach (Input input in inputs)
            {
                Input horizontalInput = input &(Input.Left | Input.Right);

                if (horizontalInput != lastInput)
                {
                    sb.Append($"{frame}{(lastInput == Input.Neutral ? "p" : lastInput == Input.Left ? "L" : lastInput == Input.Right ? "R" : "LR")} ");
                    frame = 0;
                }

                lastInput = horizontalInput;
                frame++;
            }

            sb.Append($"{frame}{(lastInput == Input.Neutral ? "p" : lastInput == Input.Left ? "L" : lastInput == Input.Right ? "R" : "LR")} ");

            return sb.ToString().Trim();
        }

        public static string GetMacro(List<Input> inputs)
        {
            if (inputs.Count == 0)
                return "";

            StringBuilder sb = new StringBuilder();

            Input Direction = Input.Neutral, NextDirection;

            foreach (Input input in inputs)
            {
                bool InputChanged = false;

                NextDirection = input & Input.Right | input & Input.Left;

                if (Direction != NextDirection)
                {
                    if (Direction != Input.Neutral)
                    {
                        sb.Append((Direction == Input.Right ? "RightArrow" : "LeftArrow") + "(R)");
                        InputChanged = true;
                    }

                    if (NextDirection != Input.Neutral)
                    {
                        sb.Append((InputChanged ? "," : "") + (NextDirection == Input.Right ? "RightArrow" : "LeftArrow") + "(PRP)");
                    }

                    InputChanged = true;
                }
                else if (Direction != Input.Neutral)
                {
                    sb.Append((Direction == Input.Right ? "RightArrow" : "LeftArrow") + "(RP)");
                    InputChanged = true;
                }

                if ((input & Input.Jump) == Input.Jump)
                {
                    sb.Append((InputChanged ? "," : "") + "J(PR)");

                    InputChanged = true;
                }
                if ((input & Input.Release) == Input.Release)
                {
                    sb.Append((InputChanged ? "," : "") + "K(PR)");
                }

                Direction = NextDirection;

                sb.Append('>');
            }

            return sb.ToString();
        }
    }
}
