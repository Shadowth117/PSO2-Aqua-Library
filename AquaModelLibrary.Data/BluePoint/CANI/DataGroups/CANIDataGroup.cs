using AquaModelLibrary.Helpers.Readers;
using System.Numerics;
using Half = System.Half;

namespace AquaModelLibrary.Data.BluePoint.CANI.DataGroups
{
    /// <summary>
    /// The game code has data for 0x12, 0x13, 0xD, and 0xE, however none of these are used in the game files.
    /// </summary>
    public enum CANIGroupType : byte
    {
        StaticF32 = 0x15,
        StaticF16 = 0x16,
        StaticQuatF32 = 0x17,
        StaticPackedQuat = 0x18,
        StaticMorphGroup = 0x19,
        FrameInfo = 0x0B,
        MorphFrameInfo = 0x0C,
        Dynamic0x1A_HalfVec3 = 0x1A,
        Dynamic0x1B_Vec3 = 0x1B,
        Dynamic0x1C_Quat = 0x1C,
        Dynamic0x1D_PostOp = 0x1D,
        Dynamic0x1E_PostOp = 0x1E,
        BonePalettePosScale = 0x0F,
        BonePaletteRotation = 0x10,
        MorphGroup = 0x11,
    }

    public enum TransformType : byte
    {
        Position,
        Rotation,
        Scale
    }

    public struct ChannelMapping
    {
        public int bone;
        public TransformType tfmType;
    }

    public abstract class CANIDataGroup
    {
        public CANIGroupType type;
        public ushort[] customFields = null;
        public int quantizationIndex;

        public CANIDataGroup() { }
        public CANIDataGroup(BufferedStreamReaderBE<MemoryStream> sr)
        {
            type = sr.Read<CANIGroupType>();
            var customFieldsCount = sr.Read<byte>();
            customFields = new ushort[customFieldsCount];
            for (int i = 0; i < customFieldsCount; i++)
            {
                customFields[i] = sr.Read<ushort>();
            }
        }
    }

    public class  CANIStaticGroup : CANIDataGroup
    {
        public int channelCount
        {
            get { return customFields[0]; }
            set { customFields[0] = (ushort)value; }
        }
        public int baseRelativeOffset
        {
            get { return customFields[2]; }
            set { customFields[2] = (ushort)value; }
        }
        public int valueRelativeOffset
        {
            get { return customFields[2] + ((customFields[0] + 7) & ~7) * 2; }
        }
        public ushort[] bonePalette = null;

        public Dictionary<int, Vector4> positions = new();
        public Dictionary<int, Vector4> rotations = new();
        public Dictionary<int, Vector4> scales = new();
        public Dictionary<int, float> morphs = new();

        public CANIStaticGroup() { }
        public CANIStaticGroup(BufferedStreamReaderBE<MemoryStream> sr, int animDataOffset) : base(sr)
        {
            bonePalette = new ushort[channelCount];
            var bookmark = sr.Position;
            sr.Seek(animDataOffset + baseRelativeOffset, SeekOrigin.Begin);
            for (int i = 0; i < channelCount; i++)
            {
                bonePalette[i] = sr.Read<ushort>();
            }
            sr.Seek(animDataOffset + valueRelativeOffset, SeekOrigin.Begin);
            for (int i = 0; i < channelCount; i++)
            {
                var boneIndex = bonePalette[i] / 0x30;
                var transformType = bonePalette[i] % 0x30;
                switch (type)
                {
                    case CANIGroupType.StaticMorphGroup:
                        morphs[bonePalette[i] / 4] = sr.Read<float>();
                        break;
                    case CANIGroupType.StaticQuatF32:
                        rotations[boneIndex] = sr.Read<Vector4>();
                        break;
                    case CANIGroupType.StaticPackedQuat:
                        var quatLong = sr.Read<ushort>() | (ulong)sr.Read<ushort>() << 16 | (ulong)sr.Read<ushort>() << 32;
                        rotations[boneIndex] = UnpackQuat(quatLong);
                        break;
                    case CANIGroupType.StaticF32:
                        switch (transformType)
                        {
                            case 0x0:
                                scales[boneIndex] = new Vector4(sr.Read<float>(), sr.Read<float>(), sr.Read<float>(), 0);
                                break;
                            case 0x20:
                                positions[boneIndex] = new Vector4(sr.Read<float>(), sr.Read<float>(), sr.Read<float>(), 0);
                                break;
                        }
                        break;
                    case CANIGroupType.StaticF16:
                        switch(transformType)
                        {
                            case 0x0:
                                scales[boneIndex] = new Vector4((float)sr.Read<Half>(), (float)sr.Read<Half>(), (float)sr.Read<Half>(), 0);
                                break;
                            case 0x20:
                                positions[boneIndex] = new Vector4((float)sr.Read<Half>(), (float)sr.Read<Half>(), (float)sr.Read<Half>(), 0);
                                break;
                        }
                        break;
                }
            }

            sr.Seek(bookmark, SeekOrigin.Begin);
        }

        public static Vector4 UnpackQuat(ulong packedQuat)
        {
            var reconstructionType = (packedQuat & 3);
            float roundingFactor = (float)(1 / Math.Sqrt(2.0));
            float value0 = ((packedQuat >> 2) & 0x7FFF) / 32767f * 2f * roundingFactor - roundingFactor;
            float value1 = ((packedQuat >> 17) & 0x7FFF) / 32767f * 2f * roundingFactor - roundingFactor;
            float value2 = ((packedQuat >> 32) & 0xFFFF) / 65535f * 2f * roundingFactor - roundingFactor;
            float value3 = MathF.Sqrt(MathF.Max(0f, 1f - value0 * value0 - value1 * value1 - value2 * value2));

            switch (reconstructionType)
            {
                case 0: return new Vector4(value3, value1, value0, value2);  
                case 1: return new Vector4(value2, value3, value0, value1);  
                case 2: return new Vector4(value2, value1, value3, value0);  
                default: return new Vector4(value2, value1, value0, value3); 
            }
        }
    }

    public class CANIBonePaletteGroup : CANIDataGroup
    {
        public int boneCount
        {
            get { return customFields[0]; }
            set { customFields[0] = (ushort)value; }
        }
        public int baseRelativeOffset
        {
            get { return customFields[2]; }
            set { customFields[2] = (ushort)value; }
        }
        public int baseChannelIndex
        {
            get { return customFields[3]; }
            set { customFields[3] = (ushort)value; }
        }
        public ushort[] bonePalette = null;
        public CANIBonePaletteGroup() { }
        public CANIBonePaletteGroup(BufferedStreamReaderBE<MemoryStream> sr, CANIPartitionInfo set) : base(sr)
        {
            bonePalette = new ushort[boneCount];
            var bookmark = sr.Position;
            sr.Seek(set.animDataOffset + baseRelativeOffset, SeekOrigin.Begin);
            for(int i = 0; i < boneCount; i++)
            {
                bonePalette[i] = sr.Read<ushort>();
            }

            sr.Seek(bookmark, SeekOrigin.Begin);
        }

        public void GetChannelMapping(Dictionary<int, ChannelMapping> mapping)
        {
            for (int i = 0; i < bonePalette.Length; i++)
            {
                int v = bonePalette[i];
                ChannelMapping map = new ChannelMapping();
                int channel = (baseChannelIndex / 0x20) + i;
                map.bone = v / 0x30;

                int tfm = v % 0x30;
                switch(tfm)
                {
                    case 0:
                        map.tfmType = TransformType.Scale;
                        break;
                    case 0x10:
                        map.tfmType = TransformType.Rotation;
                        break;
                    case 0x20:
                    default:
                        map.tfmType = TransformType.Position;
                        break;
                }
                mapping.Add(channel, map);
            }
        }
    }


    public class CANIMorphGroup : CANIDataGroup
    {
        public int channelCount
        {
            get { return customFields[0]; }
            set { customFields[0] = (ushort)value; }
        }
        public int baseRelativeOffset
        {
            get { return customFields[2]; }
            set { customFields[2] = (ushort)value; }
        }
        public int baseChannelIndex
        {
            get { return customFields[3] / 0x20; }
            set { customFields[3] = (ushort)(value * 0x20); }
        }
        public ushort[] morphMapping = null;
        public List<List<float>> morphframesList = new();
        public CANIMorphGroup() { }
        public CANIMorphGroup(BufferedStreamReaderBE<MemoryStream> sr, CANIPartitionInfo set) : base(sr)
        {
            morphMapping = new ushort[channelCount];
            var bookmark = sr.Position;
            sr.Seek(set.animDataOffset + baseRelativeOffset, SeekOrigin.Begin);
            for (int i = 0; i < channelCount; i++)
            {
                morphMapping[i] = sr.Read<ushort>();
            }

            sr.Seek(bookmark, SeekOrigin.Begin);
        }

        public void ParseMorphKeyFrames(BufferedStreamReaderBE<MemoryStream> sr, CANIHeader hdr, CANIPartitionInfo set, CANIFrameInfo valuesGroup)
        {
            switch (type)
            {
                case CANIGroupType.MorphGroup:
                    sr.Seek(set.frameDataOffset + valuesGroup.frameOffset, SeekOrigin.Begin);
                    for (int i = 0; i < channelCount; i++)
                    {
                        morphframesList.Add(new List<float>());
                    }
                    for (int f = 0; f < hdr.hdrStruct.frameCount0; f++)
                    {
                        for (int i = 0; i < channelCount; i++)
                        {
                            //Yes, the weight is stored as big endian, oddly
                            var weight = sr.ReadBE<float>(true); 
                            morphframesList[i].Add(weight);
                        }
                    }
                    break;
            }
        }
    }

    public class CANIDynamicGroup : CANIDataGroup
    {
        public int channelCount
        {
            get { return (customFields[0] & 0x7FF); }
            set { customFields[0] = (ushort)((customFields[0] & ~0x7FF) | (value & 0x7FF)); }
        }
        public int stride
        {
            get { return (customFields[0] >> 15); }
            set { customFields[0] = (ushort)((value << 15) | (customFields[0] & 0x7FF)); }
        }
        public ushort baseQuantRelativeOffset
        {
            get { return customFields[2]; }
            set { customFields[2] = value;  }
        }
        public int baseChannelIndex
        {
            get { return customFields[3]; }
            set { customFields[3] = (ushort)(value);  }
        }
        public int baseOffset;
#if DEBUG
        public List<List<ulong[]>> unprocessedValuesListList = new List<List<ulong[]>>();
#endif
        /// <summary>
        /// Ordered by channel, then frame. The channel mapping is needed to get the bone and transformation type these go to.
        /// </summary>
        public List<List<Vector4>> valuesListList = new List<List<Vector4>>();

        public const uint Dyn0x1B_MultConst_1A = 0x7FFFFE00;
        public const uint Dyn0x1B_MultConst_1B = 0x7FFFFC00;
        public const uint Dyn0x1B_MultConst_2A = 0xFFFFFC00;
        public const uint Dyn0x1B_MultConst_2B = 0xFFFFF800;
        public const float Dyn0x1C_QuatBaseConst = -0.70710677f;
        public const float Dyn0x1C_Sqrt2Const = 1.41421354f;
        public const float Dyn0x1DE_ScaleConst = 32768f;
        private const float Dyn0x1DE_InvWeightConst0 = 0.008323055f;   
        private const float Dyn0x1DE_InvWeightConst1 = -0.000187597f;  
        private const float Dyn0x1DE_InvWeightConst2 = -0.1666667f;     
        private const float Dyn0x1DE_WeightConst0 = 0.0415748f;       
        private const float Dyn0x1DE_WeightConst1 = -0.00129211f;     
        private const float Dyn0x1DE_WeightConst2 = -0.5f;            

        public CANIDynamicGroup() { }
        public CANIDynamicGroup(BufferedStreamReaderBE<MemoryStream> sr, int _baseOffset) : base(sr)
        {
            baseOffset = _baseOffset;
        }

        /// <summary>
        /// Gets channel values if they exist and encodes them back to ulongs for use if found
        /// </summary>
        public bool GetChannelValues(int channelIndex, int frame, out ulong lowValue, out ulong highValue, out Vector4 unprocessedValue)
        {
            int baseId = baseChannelIndex / 0x20;
            lowValue = 0;
            highValue = 0;
            unprocessedValue = new Vector4();
            if (baseId <= channelIndex && baseId + valuesListList.Count > channelIndex)
            {
                channelIndex -= baseId;
                var value = valuesListList[channelIndex][frame];
                unprocessedValue = value;
                lowValue = (ulong)(uint)BitConverter.SingleToInt32Bits(value[0])
                    | ((ulong)(uint)BitConverter.SingleToInt32Bits(value[1]) << 32);
                highValue = (ulong)(uint)BitConverter.SingleToInt32Bits(value[2])
                    | ((ulong)(uint)BitConverter.SingleToInt32Bits(value[3]) << 32);

                return true;
            }

            return false;
        }

        public void DequantizeData(BufferedStreamReaderBE<MemoryStream> sr, ulong lowValue, ulong highValue, int channelIndex, int frameIndex)
        {
            if (channelIndex >= valuesListList.Count)
            {
#if DEBUG
                unprocessedValuesListList.Add(new List<ulong[]>());
#endif
                valuesListList.Add(new List<Vector4>());
            }
#if DEBUG
            unprocessedValuesListList[channelIndex].Add(new ulong[] { lowValue, highValue });
#endif
            switch (type)
            {
                case CANIGroupType.Dynamic0x1A_HalfVec3:
                    valuesListList[channelIndex].Add(new Vector4(
                        (float)BitConverter.UInt16BitsToHalf((ushort)((lowValue >> 0) & 0xFFFF)),
                        (float)BitConverter.UInt16BitsToHalf((ushort)((lowValue >> 16) & 0xFFFF)),
                        (float)BitConverter.UInt16BitsToHalf((ushort)((lowValue >> 32) & 0xFFFF)),
                        0));
                    break;
                case CANIGroupType.Dynamic0x1B_Vec3:
                    Vector4? prevValue = null;
                    if (channelIndex != 0 && valuesListList[channelIndex - 1].Count > 0)
                    {
                        prevValue = valuesListList[channelIndex - 1][^1];
                    }
                    valuesListList[channelIndex].Add(DequantizeDynamic0x1B(sr, lowValue, channelIndex, prevValue));
                    break;
                case CANIGroupType.Dynamic0x1C_Quat:
                    valuesListList[channelIndex].Add(DequantizeDynamic0x1C(sr, lowValue, channelIndex));
                    break;
                case CANIGroupType.Dynamic0x1D_PostOp:
                    valuesListList[channelIndex].Add(DequantizeDynamic0x1D(sr, lowValue, highValue, channelIndex));
                    break;
                case CANIGroupType.Dynamic0x1E_PostOp:
                    valuesListList[channelIndex].Add(DequantizeDynamic0x1E(sr, lowValue, highValue, channelIndex));
                    break;
                default:
                    throw new Exception("Unexpected CANIGroupType!");
            }
        }

        private Vector4 DequantizeDynamic0x1E(BufferedStreamReaderBE<MemoryStream> sr, ulong lowValue, ulong highValue, int channelIndex)
        {
            var base1Eoffset = baseOffset + baseQuantRelativeOffset + channelIndex * 0x10;
            sr.Seek(base1Eoffset, SeekOrigin.Begin);

            float ax = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;
            float bx = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;
            float ay = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;
            float by = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;
            float az = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;
            float bz = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;
            float aw = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;
            float bw = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst;

            Info0x1D_0x1E_SharedLogic(lowValue, highValue, out var weight, out var xInverse, out var yInverse, out var zInverse);

            double bxInverse = -bx;
            double byInverse = -by;
            double bzInverse = -bz;
            double S0 = bx * weight + bw * xInverse; 
            S0 = Math.FusedMultiplyAdd(bz, yInverse, S0);
            S0 = Math.FusedMultiplyAdd(byInverse, zInverse, S0);
            double S1 = by * weight + bzInverse * xInverse; 
            S1 = Math.FusedMultiplyAdd(bw, yInverse, S1);
            S1 = Math.FusedMultiplyAdd(bx, zInverse, S1);
            double S2 = bz * weight + by * xInverse; 
            S2 = Math.FusedMultiplyAdd(bxInverse, yInverse, S2);
            S2 = Math.FusedMultiplyAdd(bw, zInverse, S2);
            double S3 = bw * weight + bxInverse * xInverse; 
            S3 = Math.FusedMultiplyAdd(byInverse, yInverse, S3);
            S3 = Math.FusedMultiplyAdd(bzInverse, zInverse, S3);

            double nS0 = 0f - S0, nS1 = 0f - S1, nS2 = 0f - S2;
            double outX = az * nS1 + (ay * S2 + (aw * S0 + ax * S3));
            double outY = az * S0 + (ay * S3 + (aw * S1 + ax * nS2));
            double outZ = az * S3 + (ay * nS0 + (aw * S2 + ax * S1));
            double outW = az * nS2 + (ay * nS1 + (aw * S3 + ax * nS0));

            return new Vector4((float)outX, (float)outY, (float)outZ, (float)outW);
        }

        private Vector4 DequantizeDynamic0x1D(BufferedStreamReaderBE<MemoryStream> sr, ulong lowValue, ulong highValue, int channelIndex)
        {
            int pairIndex = channelIndex / 2;
            int odd = (channelIndex % 2) * 2;
            sr.Seek(baseOffset + baseQuantRelativeOffset + pairIndex * 16 + odd, SeekOrigin.Begin);

            //Yes, we intentionally overread here because of how it's handled. Don't ask me why it's not just floats
            var baseX = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst; sr.ReadBE<short>();
            var baseY = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst; sr.ReadBE<short>();
            var baseZ = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst; sr.ReadBE<short>();
            var baseW = sr.ReadBE<short>() / Dyn0x1DE_ScaleConst; sr.ReadBE<short>();
            var baseQuat = new Quaternion(baseX, baseY, baseZ, baseW);
            Info0x1D_0x1E_SharedLogic(lowValue, highValue, out var weight, out var xInverse, out var yInverse, out var zInverse);

            double quatX = baseQuat.Y * zInverse + baseQuat.X * weight + baseQuat.W * xInverse + -baseQuat.Z * yInverse;
            double quatY = baseQuat.Z * xInverse + baseQuat.Y * weight + baseQuat.W * yInverse + -baseQuat.X * zInverse;
            double quatZ = baseQuat.X * yInverse + baseQuat.Z * weight + baseQuat.W * zInverse + -baseQuat.Y * xInverse;
            double quatW = baseQuat.W * weight + -baseQuat.X * xInverse + -baseQuat.Y * yInverse + -baseQuat.Z * zInverse;

            return new Vector4((float)quatX, (float)quatY, (float)quatZ, (float)quatW);
        }

        private static void Info0x1D_0x1E_SharedLogic(ulong lowValue, ulong highValue, out double weight, out double xInverse, out double yInverse, out double zInverse)
        {
            var valueData = new Vector3(
                BitConverter.UInt32BitsToSingle((uint)(lowValue & 0xFFFFFFFF)),
                BitConverter.UInt32BitsToSingle((uint)(lowValue >> 32)),
                BitConverter.UInt32BitsToSingle((uint)(highValue & 0xFFFFFFFF)));

            double valueMagnitudeSquared = (double)valueData.X * valueData.X + (double)valueData.Y * valueData.Y + (double)valueData.Z * valueData.Z;

            double inverseWeight = Math.FusedMultiplyAdd(Dyn0x1DE_InvWeightConst1, valueMagnitudeSquared, Dyn0x1DE_InvWeightConst0);
            inverseWeight = Math.FusedMultiplyAdd(inverseWeight, valueMagnitudeSquared, Dyn0x1DE_InvWeightConst2);
            inverseWeight = Math.FusedMultiplyAdd(inverseWeight, valueMagnitudeSquared, 1f);

            weight = Math.FusedMultiplyAdd(Dyn0x1DE_WeightConst1, valueMagnitudeSquared, Dyn0x1DE_WeightConst0);
            weight = Math.FusedMultiplyAdd(weight, valueMagnitudeSquared, Dyn0x1DE_WeightConst2);
            weight = Math.FusedMultiplyAdd(weight, valueMagnitudeSquared, 1f);

            xInverse = valueData.X * inverseWeight;
            yInverse = valueData.Y * inverseWeight;
            zInverse = valueData.Z * inverseWeight;
        }

        private Vector4 DequantizeDynamic0x1C(BufferedStreamReaderBE<MemoryStream> sr, ulong lowValue, int channelIndex)
        {
            sr.Seek(baseOffset + baseQuantRelativeOffset + channelIndex * stride * 4, SeekOrigin.Begin);
            var scaleInfo = sr.ReadBE<uint>();

            int shift0 = (int)(scaleInfo & 0xFF);
            int shift1 = (int)((scaleInfo >> 8) & 0xFF);
            int shift2 = (int)((scaleInfo >> 16) & 0xFF);
            int shift3 = (int)((scaleInfo >> 24) & 0xFF);

            uint baseX = (uint)ShiftRight_0x1C(lowValue, 64 - shift0);
            uint baseY = (uint)ShiftRight_0x1C(ShiftLeft_0x1C(lowValue, shift0), 64 - shift1);
            uint baseZ = (uint)ShiftRight_0x1C(ShiftLeft_0x1C(lowValue, shift2), 64 - shift3);

            float[] values = new float[4];
            values[0] = GetScale_0x1C(shift0) * baseX + Dyn0x1C_QuatBaseConst;
            values[1] = GetScale_0x1C(shift1) * baseY + Dyn0x1C_QuatBaseConst;
            values[2] = GetScale_0x1C(shift3) * baseZ + Dyn0x1C_QuatBaseConst;
            values[3] = (float)Math.Sqrt(Math.Max(0f, 1f - values[0] * values[0] - values[1] * values[1] - values[2] * values[2]));

            int orderShift = (0x3E - shift2 - shift3) & 0xFF;
            int orderIndex = (int)((lowValue >> (orderShift & 63)) & 3);
            switch(orderIndex)
            {
                case 0:
                    return new Vector4(values[3], values[1], values[2], values[0]);
                case 1:
                    return new Vector4(values[0], values[3], values[2], values[1]);
                case 2:
                    return new Vector4(values[0], values[1], values[3], values[2]);
                case 3:
                    return new Vector4(values[0], values[1], values[2], values[3]);
                default:
                    throw new Exception("Unexpected index!");
            }
        }
        public static float GetScale_0x1C(int scaleBase)
        {
            if (scaleBase <= 0) return Dyn0x1C_Sqrt2Const;
            if (scaleBase > 126) return 0f;
            return Dyn0x1C_Sqrt2Const / MathF.Pow(2f, scaleBase);
        }
        private ulong ShiftLeft_0x1C(ulong value, int shiftNum)
        {
            return shiftNum >= 64 ? 0 : value << shiftNum;
        }
        private ulong ShiftRight_0x1C(ulong value, int shiftNum)
        {
            return shiftNum >= 64 ? 0 : value >> shiftNum;
        }

        private Vector4 DequantizeDynamic0x1B(BufferedStreamReaderBE<MemoryStream> sr, ulong lowValue, int channelIndex, Vector4? prevValue)
        {
            sr.Seek(baseOffset + baseQuantRelativeOffset + channelIndex * 0x10, SeekOrigin.Begin);
            var multiplierBase0 = sr.ReadBE<ulong>();
            var multiplierBase1 = sr.ReadBE<ulong>();
            Get0x1BMultipliers(multiplierBase0, multiplierBase1, out var mult1, out var mult2);

            sr.Seek(baseOffset + baseQuantRelativeOffset + channelCount * 0x10 + channelIndex * stride * 4, SeekOrigin.Begin);
            var valueLocationInfo = sr.ReadBE<uint>();
            Get0x1BProcessedPreviousValue(valueLocationInfo, prevValue, out var prevValueProcessed);

            int shift0 = (int)(valueLocationInfo & 0x3F);
            int shift1 = (int)((valueLocationInfo >> 8) & 0x3F);
            int shift2 = (int)((valueLocationInfo >> 16) & 0xFF);
            int shift3 = (int)((valueLocationInfo >> 24) & 0x3F);

            var rawBaseX = (int)((uint)(lowValue >> ((64 - shift0) & 63)));
            var rawBaseY = (int)((uint)((lowValue << (shift0 & 63)) >> ((64 - shift1) & 63)));
            var rawBaseZ = (int)((uint)((lowValue << (shift2 & 63)) >> ((64 - shift3) & 63)));

            return new Vector4(
                mult1.X * rawBaseX + mult2.X + prevValueProcessed.X,
                mult1.Y * rawBaseY + mult2.Y + prevValueProcessed.Y,
                mult1.Z * rawBaseZ + mult2.Z + prevValueProcessed.Z,
                0
                );
        }

        private static void Get0x1BProcessedPreviousValue(uint quantValueInt, Vector4? prevValue, out Vector3 prevValueProcessed)
        {
            int axisIndex0 = (int)((quantValueInt >> 6) & 3);
            int axisIndex1 = (int)((quantValueInt >> 14) & 3);
            int axisIndex2 = (int)((quantValueInt >> 30) & 3);

            prevValueProcessed = new();
            if(prevValue != null)
            {
                prevValueProcessed = new Vector3(
                    axisIndex0 != 0 ? prevValue.Value[axisIndex0 - 1] : 0,
                    axisIndex1 != 0 ? prevValue.Value[axisIndex1 - 1] : 0,
                    axisIndex2 != 0 ? prevValue.Value[axisIndex2 - 1] : 0);
            }
        }

        private static void Get0x1BMultipliers(ulong quantValue0, ulong quantValue1, out Vector4 multiplier1, out Vector4 multiplier2)
        {
            multiplier1 = new Vector4();
            multiplier2 = new Vector4();
            multiplier1.X = BitConverter.UInt32BitsToSingle((uint)(quantValue0 >> 33) & Dyn0x1B_MultConst_1A);
            multiplier1.Y = BitConverter.UInt32BitsToSingle((uint)(quantValue0 >> 11) & Dyn0x1B_MultConst_1B);
            multiplier1.Z = BitConverter.UInt32BitsToSingle((uint)((quantValue0 << 10) & 0xFFFFFFFF) & Dyn0x1B_MultConst_1B);
            multiplier1.W = 0f;
            multiplier2.X = BitConverter.UInt32BitsToSingle((uint)(quantValue1 >> 32) & Dyn0x1B_MultConst_2A);
            multiplier2.Y = BitConverter.UInt32BitsToSingle((uint)(quantValue1 >> 10) & Dyn0x1B_MultConst_2B);
            multiplier2.Z = BitConverter.UInt32BitsToSingle((uint)((quantValue1 << 11) & 0xFFFFFFFF) & Dyn0x1B_MultConst_2B);
            multiplier2.W = 0f;
        }
    }

    public class CANIFrameInfo : CANIDataGroup
    {
        public int channelCount
        {
            get { return (customFields[0] & 0x7FF); }
            set { customFields[0] = (ushort)((customFields[0] & ~0x7FF) | (value & 0x7FF)); }
        }
        public int stride
        {
            get { return (customFields[0] >> 15); }
            set { customFields[0] = (ushort)((value << 15) | (customFields[0] & 0x7FF)); }
        }
        public ushort frameSizesRelativeOffset
        {
            get { return customFields[2]; }
            set { customFields[2] = value; }
        }
        public int baseChannelIndex
        {
            get { return customFields[3]; }
            set { customFields[3] = (ushort)(value); }
        }
        public int frameOffset
        {
            get { return customFields[4]; }
            set { customFields[4] = (ushort)(value); }
        }
        public int bytesPerFrame;
        public byte[] frameSizeArr = null;
        public int[] bitOffsets = null;

        public CANIFrameInfo() { }
        public CANIFrameInfo(BufferedStreamReaderBE<MemoryStream> sr, int animDataOffset, int backupBytesPerFrame) : base(sr)
        {
            bytesPerFrame = customFields.Length > 5 ? customFields[5] : backupBytesPerFrame;
            var bookmark = sr.Position;
            frameSizeArr = new byte[channelCount];
            for(int i = 0; i < channelCount; i++)
            {
                sr.Seek(frameSizesRelativeOffset + animDataOffset + i * stride, SeekOrigin.Begin);
                frameSizeArr[i] = sr.Read<byte>();
            }
            sr.Seek(bookmark, SeekOrigin.Begin);

            int bitCounter = 0;
            bitOffsets = new int[channelCount];
            for (int i = 0; i < channelCount; i++)
            {
                bitOffsets[i] = bitCounter;
                bitCounter += frameSizeArr[i];
            }
        }
    }
}
