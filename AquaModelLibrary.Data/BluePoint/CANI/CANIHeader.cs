using AquaModelLibrary.Helpers.Readers;

namespace AquaModelLibrary.Data.BluePoint.CANI
{
    /// <summary>
    /// OrbisAnim related flags
    /// </summary>
    public enum AnimFlags : ushort
    {
        /// <summary>
        /// Animation loops by playing normally, playing all keyframes in reverse, then repeating.
        /// </summary>
        PingPongLoop = 0x0001,

        /// <summary>
        /// Additive animation layer, means the keydata is intended for application on top
        /// of standard animation data, e.g. baked jiggle physics on Vanguard's belly
        /// </summary>
        AdditiveLayer = 0x0002,
    }

    //Thanks to Meowmaritus for their own notes
    public class CANIHeader
    {
        public CANIMainHeader hdrStruct;
        public List<CANIPartitionInfo> partitionInfoList = new List<CANIPartitionInfo>();

        public CANIHeader()
        {

        }

        public CANIHeader(BufferedStreamReaderBE<MemoryStream> sr)
        {
            hdrStruct = sr.Read<CANIMainHeader>();
            partitionInfoList = new List<CANIPartitionInfo>();
            for (int i = 0; i < hdrStruct.partitionsCount; i++)
            {
                partitionInfoList.Add(sr.Read<CANIPartitionInfo>());
            }
        }
    }

    public struct CANIMainHeader
    {
        public int magic;
        public int csklHash;
        /// <summary>
        /// Anim footer will be here
        /// </summary>
        public int size;
        public ushort partitionsCount;
        public ushort frameCount0;

        public int int_10;
        /// <summary>
        /// Usually 0x30
        /// </summary>
        public int partitionsOffset; 
        public int caniFooterPtr;
        public float fps;

        public AnimFlags flags;
        public ushort frameCount1;
        public float endFrameReciprocal;
        public float endFrame;
        /// <summary>
        /// Reciprocal of FPS
        /// </summary>
        public float frameDuration;
    }

    public struct CANIPartitionInfo
    {
        public int animDataOffset;
        public ushort unk0;
        public ushort unk1;
        public int frameDataOffset;
        public ushort bytesPerFrame;
        public ushort unk2;
    }
}
