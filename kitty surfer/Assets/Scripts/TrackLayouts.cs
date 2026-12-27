internal static class TrackLayouts
{
    internal const int Left = -1;
    internal const int Middle = 0;
    internal const int Right = 1;

    internal enum Layout { Easy, MirroredEasy, Medium, Hard }
    internal enum Piece { Log, Boulder, MovingLog, Fish, Shield, Bomb }

    [System.Flags]
    internal enum BlockedLanes
    {
        Left = 1 << 0,
        Middle = 1 << 1,
        Right = 1 << 2,
        LeftAndMiddle = Left | Middle,
        MiddleAndRight = Middle | Right
    }

    internal readonly struct TreeLinePlacement
    {
        private const int Length = 20;

        internal readonly int StartZ;
        internal readonly BlockedLanes Lanes;
        internal int EndZ => StartZ + Length;

        internal TreeLinePlacement(int startZ, BlockedLanes lanes)
        {
            StartZ = startZ;
            Lanes = lanes;
        }

        internal bool Blocks(int lane)
        {
            // The three flags correspond to lanes -1, 0 and 1.
            int bitIndex = lane - Left;
            BlockedLanes laneFlag = (BlockedLanes)(1 << bitIndex);
            return (Lanes & laneFlag) != 0;
        }
    }

    internal static TreeLinePlacement GetTreeLine(Layout layout, int variant)
    {
        if (layout == Layout.Medium || layout == Layout.Hard)
        {
            int startZ = layout == Layout.Medium ? 57 : 61;
            BlockedLanes pair = variant == 0 ? BlockedLanes.LeftAndMiddle : BlockedLanes.MiddleAndRight;
            return new TreeLinePlacement(startZ, pair);
        }

        BlockedLanes singleLane = (BlockedLanes)(1 << variant);
        return new TreeLinePlacement(35, singleLane);
    }

    // Each placement gives the distance into the section, the lane, and the object to spawn.
    private static readonly (int Z, int Lane, Piece Piece)[] Easy =
    {
        (8, Middle, Piece.Log),
        (22, Right, Piece.Boulder), (22, Left, Piece.Fish),
        (36, Left, Piece.Log), (36, Right, Piece.Log),
        (50, Middle, Piece.Boulder), (50, Right, Piece.Shield),
        (64, Right, Piece.Boulder), (64, Middle, Piece.Log),
        (78, Left, Piece.Log), (78, Right, Piece.Log),
        (92, Middle, Piece.Log)
    };

    private static readonly (int Z, int Lane, Piece Piece)[] Medium =
    {
        (8, Left, Piece.Log), (8, Right, Piece.Fish),
        (20, Middle, Piece.Boulder), (20, Right, Piece.Log),
        (32, Right, Piece.Boulder), (32, Left, Piece.Shield),
        (44, Middle, Piece.MovingLog),
        (56, Left, Piece.Boulder), (56, Right, Piece.Bomb),
        (68, Middle, Piece.Log), (68, Right, Piece.Boulder),
        (80, Left, Piece.Boulder), (80, Right, Piece.Log),
        (92, Middle, Piece.Log)
    };

    private static readonly (int Z, int Lane, Piece Piece)[] Hard =
    {
        (5, Middle, Piece.Boulder),
        (15, Left, Piece.Boulder), (15, Middle, Piece.Log), (15, Right, Piece.Shield),
        (27, Left, Piece.Log), (27, Right, Piece.Boulder),
        (37, Left, Piece.Boulder), (37, Right, Piece.Bomb),
        (49, Middle, Piece.MovingLog),
        (59, Right, Piece.Boulder),
        (65, Right, Piece.Fish),
        (71, Left, Piece.Boulder), (71, Right, Piece.Log),
        (81, Left, Piece.Log), (81, Right, Piece.Boulder),
        (93, Left, Piece.Log), (93, Middle, Piece.Boulder)
    };

    internal static (int Z, int Lane, Piece Piece)[] GetPlacements(Layout layout) => layout switch
    {
        Layout.Medium => Medium,
        Layout.Hard => Hard,
        _ => Easy
    };
}
