using UnityEngine;

namespace ContactTime
{
    /// <summary>
    /// Where things are in the BSL-1 room. One world unit is 10 cm, the worktop is y = 0 and the
    /// camera looks along +z, as in the Density Lab project's rooms. Positions are world units
    /// unless they say cm.
    ///
    /// The room is a teaching laboratory seen from its open side. Everything stands along the back
    /// wall, left to right in the order a student leaves by: the door on the far left with the
    /// hand-washing sink beside it, the bench with its reagent shelf in the middle, and the waste
    /// bins on the right. The furniture is from the Mixall laboratory pack; the heights below were
    /// measured off its models (ContactSceneBuilder.Mixall.cs places them).
    /// </summary>
    public static class ContactRoom
    {
        public const float Cm = 0.1f;

        // ---- The room -------------------------------------------------------------------------
        /// <summary>The bench's worktop (lab_table_2) is 79 cm above the floor.</summary>
        public const float FloorY = -7.9f;
        public const float WallZ = 0.55f;
        public const float WallLeftX = -46f, WallRightX = 48f;      // a back wall 9.4 m long
        public const float WallHeight = 28f;                        // 2.8 m

        // ---- The bench: two lab_table_2 units side by side, each 156 cm long and 74 cm deep ------
        public const float BenchX = 0f;
        public const float BenchUnitLength = 15.6f;
        /// <summary>The middle of the bench front to back; its back stands 2 cm off the wall.</summary>
        public const float BenchZ = WallZ - 0.2f - 3.7f;
        /// <summary>The worktop's surface is 4 mm above y = 0 (measured off the model).</summary>
        public const float WorktopY = 0.04f;
        /// <summary>The worktop runs from 37 cm in front of BenchZ to 31 cm behind it.</summary>
        public const float WorktopFrontZ = BenchZ - 3.7f, WorktopBackZ = BenchZ + 3.1f;
        /// <summary>The lower shelf: 39 cm above the worktop, 26 cm deep, at the back. The upper one is 30 cm higher.</summary>
        public const float ShelfY = 3.9f, UpperShelfY = 6.9f;
        public const float ShelfZ = BenchZ + 2.2f;

        /// <summary>On the worktop: the dried residue, the steel tray and the timer.</summary>
        public static readonly Vector3 ResidueAt = new Vector3(-4.5f, WorktopY, BenchZ - 0.9f);
        public static readonly Vector3 TrayAt = new Vector3(5.5f, WorktopY, BenchZ - 0.8f);
        public static readonly Vector3 TimerAt = new Vector3(11.5f, WorktopY, BenchZ - 1.6f);
        /// <summary>A stool on the floor in front of the bench, clear of the worktop in every view.</summary>
        public static readonly Vector3 StoolAt = new Vector3(-10.5f, FloorY, BenchZ - 7.5f);

        // ---- The hand-washing sink (table_1_4: 66 cm wide, 45 cm deep, its top 82 cm up) ----------
        public const float SinkX = -27f;
        public const float SinkZ = WallZ - 0.2f - 2.25f;
        /// <summary>
        /// On the wall above and beside the sink, each given by the middle of its foot: the soap
        /// dispenser (19 cm tall, 7 cm deep), the paper towel dispenser (42 cm tall, 20 cm deep) and a
        /// small steel shelf with the box of gloves on it (the box is 32 cm long and 12 cm deep).
        /// </summary>
        public static readonly Vector3 SoapAt = new Vector3(SinkX - 2.5f, 3.2f, WallZ - 0.34f);
        public static readonly Vector3 TowelsAt = new Vector3(SinkX + 2.0f, 3.4f, WallZ - 1.0f);
        public static readonly Vector3 GlovesAt = new Vector3(SinkX + 7.4f, 3.6f, WallZ - 0.75f);

        // ---- The door, in the back wall at the far left -----------------------------------------
        public const float DoorX = -38f;

        // ---- The waste bins (trashcan: four bins on stands, 252 cm wide, 37 cm deep) --------------
        public const float WasteX = 33f;
        /// <summary>The bins stand 70 cm apart; each drum is 30 cm across, centred on WasteZ.</summary>
        public const float BinSpacing = 7.0f, BinRadius = 1.5f;
        public const float WasteZ = WallZ - 0.2f - 1.9f;
    }
}
