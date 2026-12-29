using AquaModelLibrary.Data.BluePoint.CANI.DataGroups;
using AquaModelLibrary.Helpers.MathHelpers;
using AquaModelLibrary.Helpers.Readers;
using System.Numerics;

namespace AquaModelLibrary.Data.BluePoint.CANI
{
    public class CANI
    {
        public bool wasCompressed = false;
        public CANIHeader header = null;
        /// <summary>
        /// CANIFrameData structures appear to be per true bone partition in the CSKL (Sometimes the last partition is junk in these)
        /// </summary>
        public List<CANIPartition> caniPartitions = new List<CANIPartition>();
        public CANIFooter caniFooterData = null;
        public CFooter footerData;

        public CANI(byte[] file)
        {
            file = CompressionHandler.CheckCompression(file, out wasCompressed);
            using (MemoryStream ms = new MemoryStream(file))
            using (BufferedStreamReaderBE<MemoryStream> sr = new BufferedStreamReaderBE<MemoryStream>(ms))
            {
                Read(sr);
            }
        }

        private void Read(BufferedStreamReaderBE<MemoryStream> sr)
        {
            //Read CANI footer and header data
            sr.Seek(sr.BaseStream.Length - 0xC, System.IO.SeekOrigin.Begin);
            footerData = sr.Read<CFooter>();

            sr.Seek(0, SeekOrigin.Begin);
            header = new CANIHeader(sr);

            sr.Seek(header.hdrStruct.caniFooterPtr, System.IO.SeekOrigin.Begin);
            caniFooterData = new CANIFooter(sr);

            foreach (var set in header.partitionInfoList)
            {
                caniPartitions.Add(ReadPartitionData(sr, header, set));
            }
        }

        private CANIPartition ReadPartitionData(BufferedStreamReaderBE<MemoryStream> sr, CANIHeader hdr, CANIPartitionInfo set)
        {
            CANIPartition partition = new();
            sr.Seek(set.animDataOffset, System.IO.SeekOrigin.Begin);
            int baseOffset = set.animDataOffset;

            //Parse data type header blocks
            //Typically the first groupSet will never be used, but in rare cases
            //there's no CANIFrameInfo and we do a special handling for that.
            CANIGroupSet groupSet = new CANIGroupSet();
            partition.groupSets.Add(groupSet);
            while (sr.Position + 2 <= sr.BaseStream.Length)
            {
                var type = sr.Peek<CANIGroupType>();
                if(type == 0)
                {
                    break;
                }
                switch(type)
                {
                    case CANIGroupType.Dynamic0x1A_HalfVec3:
                    case CANIGroupType.Dynamic0x1B_Vec3:
                    case CANIGroupType.Dynamic0x1C_Quat:
                    case CANIGroupType.Dynamic0x1D_PostOp:
                    case CANIGroupType.Dynamic0x1E_PostOp:
                        var info = new CANIDynamicGroup(sr, baseOffset);
                        groupSet.quantInfoList.Add(info);
                        if(type == CANIGroupType.Dynamic0x1B_Vec3)
                        {
                            groupSet.infoB = info;
                        }
                        break;
                    case CANIGroupType.FrameInfo:
                        var quantValue = new CANIFrameInfo(sr, baseOffset, set.bytesPerFrame);
                        groupSet = new CANIGroupSet() { frameInfo = quantValue };
                        partition.groupSets.Add(groupSet);
                        break;
                    case CANIGroupType.MorphFrameInfo:
                        groupSet.morphFrameInfo = new CANIFrameInfo(sr, baseOffset, set.bytesPerFrame);
                        break;
                    case CANIGroupType.StaticF32:
                    case CANIGroupType.StaticF16:
                    case CANIGroupType.StaticQuatF32:
                    case CANIGroupType.StaticPackedQuat:
                    case CANIGroupType.StaticMorphGroup:
                        partition.staticGroups.Add(new CANIStaticGroup(sr, baseOffset));
                        break;
                    case CANIGroupType.BonePalettePosScale:
                    case CANIGroupType.BonePaletteRotation:
                        groupSet.bonePaletteGroups.Add(new CANIBonePaletteGroup(sr, set));
                        break;
                    case CANIGroupType.MorphGroup:
                        groupSet.morphGroup = new CANIMorphGroup(sr, set);
                        break;
                    default:
                        throw new Exception($"Unexpected group type at: {sr.Position:X}");
                }
            }
            foreach(var gpSet in partition.groupSets)
            {
                int gpSetFrameCount = gpSet.frameInfo == null ? 1 : hdr.hdrStruct.frameCount0;
                for(int i = 0; i < gpSetFrameCount; i++)
                {
                    foreach(var gp in gpSet.quantInfoList)
                    {
                        var gpChannelCount = gp.type == CANIGroupType.Dynamic0x1D_PostOp ? ((gp.channelCount + 1) / 2) * 2 : gp.channelCount;
                        for (int j = 0; j < gpChannelCount; j++)
                        {
                            var channelIndex = (gp.baseChannelIndex / 0x20) + j;
                            ulong lowValue = 0;
                            ulong highValue = 0;
                            if((gp.type is CANIGroupType.Dynamic0x1D_PostOp or CANIGroupType.Dynamic0x1E_PostOp) && gpSet.infoB != null && gpSet.infoB.GetChannelValues(channelIndex, i, out ulong _lowValue, out ulong _highValue, out Vector4 _unprocessedValue))
                            {
                                lowValue = _lowValue;
                                highValue = _highValue;
                            } else if(gpSet.frameInfo != null && gpSet.frameInfo.bitOffsets.Length > channelIndex)
                            {
                                ExtractFrameData(sr, set.frameDataOffset + i * set.bytesPerFrame + gpSet.frameInfo.frameOffset, gpSet.frameInfo.bitOffsets[channelIndex], gpSet.frameInfo.frameSizeArr[channelIndex], out lowValue, out highValue, set.bytesPerFrame);
                            }
                            gp.DequantizeData(sr, lowValue, highValue, j, i);
                        }
                    }
                }

                //Morph data is a bit different so we parse it separately
                if (gpSet.morphGroup != null)
                {
                    gpSet.morphGroup.ParseMorphKeyFrames(sr, hdr, set, gpSet.morphFrameInfo);
                }
            }

             return partition;
        }

        public void GetAnimData(CSKL.CSKL cskl, out Dictionary<int, List<Vector3>> posFrameDict, out Dictionary<int, List<Quaternion>> rotFrameDict, out Dictionary<int, List<Vector3>> sclFrameDict, out Dictionary<int, List<float>> morphDict)
        {
            posFrameDict = new Dictionary<int, List<Vector3>>();
            rotFrameDict = new Dictionary<int, List<Quaternion>>();
            sclFrameDict = new Dictionary<int, List<Vector3>>();
            morphDict = new Dictionary<int, List<float>>();

            int prevBoneCount = 0;
            int prevMorphCount = 0;
            for(int p = 0; p < caniPartitions.Count; p++)
            {
                var part = caniPartitions[p];

                //Static section, only one frame to put for these
                foreach(var sgp in part.staticGroups)
                {
                    for(int i = 0; i < sgp.bonePalette.Length; i++)
                    {
                        var bn = sgp.bonePalette[i] / 0x30;
                        var morphId = sgp.bonePalette[i] / 4;
                        if(sgp.positions.ContainsKey(bn))
                        {
                            posFrameDict[bn + prevBoneCount] = new List<Vector3> { new Vector3(sgp.positions[bn].X, sgp.positions[bn].Y, sgp.positions[bn].Z) };
                        }
                        if (sgp.rotations.ContainsKey(bn))
                        {
                            rotFrameDict[bn + prevBoneCount] = new List<Quaternion> { sgp.rotations[bn].ToQuat() };
                        }
                        if (sgp.scales.ContainsKey(bn))
                        {
                            sclFrameDict[bn + prevBoneCount] = new List<Vector3> { new Vector3(sgp.scales[bn].X, sgp.scales[bn].Y, sgp.scales[bn].Z) };
                        }
                        if (sgp.morphs.ContainsKey(morphId))
                        {
                            morphDict[morphId + prevMorphCount] = new List<float> { sgp.morphs[morphId] };
                        }
                    }
                }

                //Partition groupSets for dynamic 
                foreach (var groupSet in part.groupSets)
                {
                    Dictionary<int, ChannelMapping> mappingByChannelId = new();
                    foreach (var bp in groupSet.bonePaletteGroups)
                    {
                        bp.GetChannelMapping(mappingByChannelId);
                    }

                    foreach (var info in groupSet.quantInfoList)
                    {
                        var baseIndex = info.baseChannelIndex / 0x20;
                        foreach (var map in mappingByChannelId)
                        {
                            var channel = map.Key;
                            if(channel >= info.valuesListList.Count + baseIndex || channel < baseIndex)
                            {
                                continue;
                            }

                            //We intentionally replace here in the offchance that there is a duplicate entry.
                            //0x1D and 0x1E types alter 0x1B values and so should replace them if they overlap
                            switch (map.Value.tfmType)
                            {
                                case TransformType.Position:
                                    posFrameDict[map.Value.bone + prevBoneCount] = info.valuesListList[channel - baseIndex].ConvertAll(x => new Vector3(x.X, x.Y, x.Z));
                                    break;
                                case TransformType.Rotation:
                                    rotFrameDict[map.Value.bone + prevBoneCount] = info.valuesListList[channel - baseIndex].ConvertAll(x => new Quaternion(x.X, x.Y, x.Z, x.W));
                                    break;
                                case TransformType.Scale:
                                    sclFrameDict[map.Value.bone + prevBoneCount] = info.valuesListList[channel - baseIndex].ConvertAll(x => new Vector3(x.X, x.Y, x.Z));
                                    break;
                            }
                        }
                    }
                    if(groupSet.morphGroup != null)
                    {
                        for(int m = 0; m < groupSet.morphGroup.morphframesList.Count; m++)
                        {
                            var morphId = groupSet.morphGroup.morphMapping[m] / 4;
                            morphDict[morphId + prevMorphCount] = groupSet.morphGroup.morphframesList[m].ToList();
                        }
                    }
                }

                prevBoneCount += cskl.partitions[p].boneCount;
                prevMorphCount += cskl.partitions[p].morphTargetCount;
            }

            if ((header.hdrStruct.flags & AnimFlags.AdditiveLayer) > 0)
            {
                for(int i = 0; i < cskl.transforms.Count; i++)
                {
                    var tfm = cskl.transforms[i];
                    if(posFrameDict.ContainsKey(i))
                    {
                        for(int j = 0; j < posFrameDict[i].Count; j++)
                        {
                            posFrameDict[i][j] = tfm.position + Vector3.Transform(tfm.scale * new Vector3(posFrameDict[i][j].X, posFrameDict[i][j].Y, posFrameDict[i][j].Z), tfm.rotation);
                        }
                    }
                    if (rotFrameDict.ContainsKey(i))
                    {
                        for (int j = 0; j < rotFrameDict[i].Count; j++)
                        {
                            rotFrameDict[i][j] = Quaternion.Normalize(tfm.rotation * rotFrameDict[i][j]);
                        }
                    }
                    if (sclFrameDict.ContainsKey(i))
                    {
                        for (int j = 0; j < sclFrameDict[i].Count; j++)
                        {
                            sclFrameDict[i][j] = tfm.scale * sclFrameDict[i][j];
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Read the raw animation frame data.
        /// The game itself uses SIMD operations to read these that read the current frame and the next together
        /// </summary>
        private static void ExtractFrameData(BufferedStreamReaderBE<MemoryStream> sr, int frameOffset, long bitOffset, int frameSize, out ulong lowValue, out ulong highValue, int frameLength)
        {
            lowValue = 0;
            highValue = 0;
            if (frameSize <= 0) return;
            if (frameSize <= 0x40)
            {
                lowValue = ExtractFrameDataInternal(sr, frameOffset, bitOffset, frameSize, frameLength);
            } else
            {
                int multiplier = 2;
                if (frameSize < 0x80)
                {
                    multiplier = 3;
                }
                else if (frameSize >= 0x80)
                {
                    multiplier = 4;
                }
                ulong[] values = new ulong[4];
                for (int i = 0; i < 4; i++)
                {
                    values[i] = (uint)(ExtractFrameDataInternal(sr, frameOffset, bitOffset + 32 * (multiplier - (i + 1)), 32, frameLength) >> 32);
                }
                lowValue = values[0] | (values[1] << 32);
                highValue = values[2] | (values[3] << 32);
            }
        }

        /// <summary>
        /// In most cases we can read substantially faster like this.
        /// We fall back to <see cref="ExtractFrameDataInternalExact"/> if we need the fuller implementation.
        /// </summary>
        private static ulong ExtractFrameDataInternal(BufferedStreamReaderBE<MemoryStream> sr, int frameOffset, long bitOffset, int width, int frameLength)
        {
            long relativeOffset = bitOffset >> 3;
            int bitsInto9thByteCount = (int)(bitOffset & 7);
            int bytelength = bitsInto9thByteCount == 0 ? 8 : 9;

            if (relativeOffset <= (long)frameLength - bytelength)
            {
                int finalOffset = frameOffset + (int)relativeOffset;
                sr.Seek(finalOffset, SeekOrigin.Begin);
                ulong valueA = sr.ReadBigEndianUInt64();
                if (bitsInto9thByteCount == 0) return valueA;

                sr.Seek(finalOffset + 1, SeekOrigin.Begin);
                ulong valueB = sr.ReadBigEndianUInt64();
                return (valueA << bitsInto9thByteCount) | (valueB >> (8 - bitsInto9thByteCount));
            }

            return ExtractFrameDataInternalExact(sr, frameOffset, bitOffset, width, frameLength);
        }

        private static ulong ExtractFrameDataInternalExact(BufferedStreamReaderBE<MemoryStream> sr, int frameOffset, long bitOffset, int width, int frameLength)
        {
            if (width <= 0) return 0;
            ulong value = 0;
            var frameData = sr.ReadBytes(frameOffset + (bitOffset >> 3), 9); //It's okay if this overreads. Worst case it runs into the CANI footer
            for (long pos = 0; pos < 64; pos++)
            {
                var localPos = bitOffset + pos;
                var localBit = (bitOffset & 7) + pos;
                int byteIdx = (int)(localBit >> 3);
                if ((localPos >> 3) >= frameLength)
                {
                    value <<= 1;
                    continue;
                }
                int bit = 7 - (int)(localPos & 7);
                ulong bitVal = (ulong)((frameData[byteIdx] >> bit) & 1);
                value = (value << 1) | bitVal;
            }
            return value;
        }
    }
}
