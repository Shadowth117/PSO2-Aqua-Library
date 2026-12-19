using AquaModelLibrary.Helpers.Readers;
using System.Numerics;

namespace AquaModelLibrary.Data.BluePoint.CGPR
{
    public abstract class CGPRSubObject : CGPRBaseObject
    {
        public CGPRDeSSubMagic DeSmagic
        {
            get
            {
                return (CGPRDeSSubMagic)mainHeader.magic;
            }
            set
            {
                mainHeader.magic = (uint)value;
            }
        }
        public CGPRSOTCSubMagic SOTCmagic
        {
            get
            {
                return (CGPRSOTCSubMagic)mainHeader.magic;
            }
            set
            {
                mainHeader.magic = (uint)value;
            }
        }

        public CGPRSubObject() { }

        public CGPRSubObject(BufferedStreamReaderBE<MemoryStream> sr)
        {
            throw new NotImplementedException();
        }

        public static CGPRSubObject ReadSubObject(BufferedStreamReaderBE<MemoryStream> sr, BPEra newEra)
        {
            return ReadSubObject(sr, new CGPRBaseObject() { mainHeader = new CGPRCommonHeader(0, new CLength(1, BPEra.DemonsSouls)) });
        }

        public static CGPRSubObject ReadSubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRBaseObject parent)
        {
            var common = new CGPRCommonHeader(sr, parent.era);
            var cgprDataType = CGPRSubObjectMapper.GetCGPRSubObjectType(common, parent);

            switch (cgprDataType)
            {
                case CGPRSubType.Byte:
                    return new CGPRByte_SubObject(sr, common);
                case CGPRSubType.UInt16:
                    return new CGPRUint16_SubObject(sr, common);
                case CGPRSubType.UInt32:
                    return new CGPRUint32_SubObject(sr, common);
                case CGPRSubType.UInt64:
                    return new CGPRUint64_SubObject(sr, common);
                case CGPRSubType.Vector3:
                    return new CGPRVector3_SubObject(sr, common);
                case CGPRSubType.Vector4:
                    return new CGPRVector4_SubObject(sr, common);
                case CGPRSubType.Matrix4x3:
                    return new CGPRMatrix4x3_SubObject(sr, common);
                case CGPRSubType.String:
                    return new CGPRString_SubObject(sr, common);
                case CGPRSubType.CountedStringArray:
                    return new CGPRCountedStringArray_SubObject(sr, common);
                case CGPRSubType.CountedSubObjectArray:
                    return new CGPRCountedSubObjectArray_SubObject(sr, common);
                case CGPRSubType.BareSubObjectArray:
                    return new CGPRBareSubObjectArray_SubObject(sr, common);
                case CGPRSubType.MultiSubObjectArray:
                    return new CGPRMultiSubObjectArray_SubObject(sr, common);
                case CGPRSubType.MultiSubObjectArrayVariable:
                    return new CGPRMultiSubObjectArrayVariable_SubObject(sr, common);
                case CGPRSubType.CountedProperties:
                    return new CGPRCountedPropertyArray_SubObject(sr, common);
                case CGPRSubType.MultiPropertyArray:
                    return new CGPRMultiPropertyArray_SubObject(sr, common);
                case CGPRSubType.CountedEvaulatorArray:
                    return new CGPRCountedEvaluatorArray_SubObject(sr, common);
                case CGPRSubType.Skip:
                    return new CGPRGeneric_SubObject(sr, common);
                default:
                    throw new NotImplementedException();
            }
        }

        public static CGPRSubObject ReadProperty(BufferedStreamReaderBE<MemoryStream> sr, CGPRBaseObject parent)
        {
            var common = new CGPRCommonHeader(sr, parent.era);
            var cgprDataType = CGPRSubObjectMapper.GetCGPRSubObjectType(common, parent);
            switch (cgprDataType)
            {
                case CGPRSubType.Byte:
                    return new CGPRByte_SubObject(sr, common);
                case CGPRSubType.UInt16:
                    return new CGPRUint16_SubObject(sr, common);
                case CGPRSubType.UInt32:
                    return new CGPRUint32_SubObject(sr, common);
                case CGPRSubType.UInt32x2:
                    return new CGPRUint32x2_SubObject(sr, common);
                case CGPRSubType.Vector3:
                    return new CGPRVector3_SubObject(sr, common);
                case CGPRSubType.Vector4:
                    return new CGPRVector4_SubObject(sr, common);
                case CGPRSubType.Matrix4x3:
                    return new CGPRMatrix4x3_SubObject(sr, common);
                case CGPRSubType.String:
                    return new CGPRString_SubObject(sr, common);
                case CGPRSubType.CountedStringArray:
                    return new CGPRCountedStringArray_SubObject(sr, common);
                case CGPRSubType.SubObject:
                    return new CGPRSubObject_SubObject(sr, common);
                case CGPRSubType.CountedProperties:
                    return new CGPRCountedPropertyArray_SubObject(sr, common);
                case CGPRSubType.MultiPropertyArray:
                    return new CGPRMultiPropertyArray_SubObject(sr, common);
                case CGPRSubType.CountedEvaulatorArray:
                    return new CGPRCountedEvaluatorArray_SubObject(sr, common);
                case CGPRSubType.EvaluatorInput:
                    return new CGPREvaluatorInput(sr, common);
                case CGPRSubType.Skip:
                    return new CGPRGeneric_SubObject(sr, common);
                default:
                    throw new NotImplementedException();
            }
        }

        protected void CheckEndParse(BufferedStreamReaderBE<MemoryStream> sr, long position)
        {
            var expectedEndPos = position + mainHeader.GetLengthWithHeaderLength();
            if (sr.Position != expectedEndPos)
            {
                throw new Exception("Unexpected SubObject Length!");
            }
        }
    }

    public class CGPRGeneric_SubObject : CGPRSubObject
    {
        public byte[] bytes = null;

        public CGPRGeneric_SubObject() { }

        public CGPRGeneric_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            bytes = sr.ReadBytesSeek(mainHeader.GetTrueLength());
        }
    }
    public class CGPRSubObject_SubObject : CGPRSubObject
    {
        public CGPRSubObject subObject = null;

        public CGPRSubObject_SubObject() { }

        public CGPRSubObject_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            subObject = ReadSubObject(sr, this);
        }
    }
    public class CGPREvaluatorInput : CGPRSubObject
    {
        public byte[] bytes = null;

        public CGPREvaluatorInput() { }

        public CGPREvaluatorInput(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            bytes = sr.ReadBytesSeek(mainHeader.GetTrueLength());
        }
    }
    public class CGPRByte_SubObject : CGPRSubObject
    {
        public byte bt_00;

        public CGPRByte_SubObject() { }

        public CGPRByte_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            bt_00 = sr.Read<byte>();
        }
    }
    public class CGPRUint16_SubObject : CGPRSubObject
    {
        public short sht_00;

        public CGPRUint16_SubObject() { }

        public CGPRUint16_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            sht_00 = sr.Read<short>();
        }
    }
    /// <summary>
    /// No noted subobject count
    /// </summary>
    public class CGPRBareSubObjectArray_SubObject : CGPRSubObject
    {
        public List<CGPRSubObject> subObjects = new List<CGPRSubObject>();

        public CGPRBareSubObjectArray_SubObject() { }
        public CGPRBareSubObjectArray_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position - mainHeader.GetHeaderStructSize();
            while (sr.Position < position + mainHeader.GetLengthWithHeaderLength())
            {
                subObjects.Add(ReadSubObject(sr, this));
            }
            CheckEndParse(sr, position);
        }
    }
    public class CGPRCountedSubObjectArray_SubObject : CGPRSubObject
    {
        public List<CGPRSubObject> subObjects = new List<CGPRSubObject>();
        public ushort usht_00;
        public ushort usht_02;

        public CGPRCountedSubObjectArray_SubObject() { }
        public CGPRCountedSubObjectArray_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position - mainHeader.GetHeaderStructSize();
            ushort subStructCount = sr.Read<ushort>();

            //Weird edge case where sometimes this is just an int or two shorts? Seen in ground_base_5e335f49.cmdl in DeSR
            if (mainHeader.GetTrueLength() == 0x4)
            {
                usht_00 = subStructCount;
                usht_02 = sr.ReadBE<ushort>();
            }
            else
            {
                for (int i = 0; i < subStructCount; i++)
                {
                    subObjects.Add(ReadSubObject(sr, this));
                }
            }
            CheckEndParse(sr, position);
        }
    }
    public class CGPRCountedPropertyArray_SubObject : CGPRSubObject
    {
        public List<CGPRSubObject> subObjects = new List<CGPRSubObject>();
        public CGPRCountedPropertyArray_SubObject() { }
        public CGPRCountedPropertyArray_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position - mainHeader.GetHeaderStructSize();
            ushort subStructCount = sr.Read<ushort>();

            for (int i = 0; i < subStructCount; i++)
            {
                subObjects.Add(ReadProperty(sr, this));
            }
            CheckEndParse(sr, position);
        }
    }

    public class CGPRCountedEvaluatorArray_SubObject : CGPRSubObject
    {
        public List<CGPRSubObject> subObjects = new List<CGPRSubObject>();
        public CGPRCountedEvaluatorArray_SubObject() { }
        public CGPRCountedEvaluatorArray_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position - mainHeader.GetHeaderStructSize();
            ushort subStructCount = sr.Read<ushort>();

            for (int i = 0; i < subStructCount; i++)
            {
                subObjects.Add(ReadProperty(sr, this));
            }
            CheckEndParse(sr, position);
        }
    }
    public class CGPRMultiSubObjectArray_SubObject : CGPRSubObject
    {
        public List<CGPRSubObjectSet> subObjectsList = new List<CGPRSubObjectSet>();

        public CGPRMultiSubObjectArray_SubObject() { }
        public CGPRMultiSubObjectArray_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position - mainHeader.GetHeaderStructSize();
            ushort subStructCount = sr.Read<ushort>();
            if (subStructCount != 0)
            {
                ushort subObjectCount = sr.Read<ushort>();
                for (int s = 0; s < subStructCount; s++)
                {
                    var set = new CGPRSubObjectSet();
                    for (int i = 0; i < subObjectCount; i++)
                    {
                        set.subObjects.Add(ReadSubObject(sr, this));
                    }
                    if (s != subStructCount - 1)
                    {
                        set.shtEnd = sr.ReadBE<short>();
                    }
                    subObjectsList.Add(set);
                }
            }
            CheckEndParse(sr, position);
        }
        public class CGPRSubObjectSet
        {
            public List<CGPRSubObject> subObjects = new List<CGPRSubObject>();
            public short shtEnd;
        }
    }
    public class CGPRMultiSubObjectArrayVariable_SubObject : CGPRSubObject
    {
        public List<List<CGPRSubObject>> subObjectsList = new List<List<CGPRSubObject>>();

        public CGPRMultiSubObjectArrayVariable_SubObject() { }
        public CGPRMultiSubObjectArrayVariable_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position - mainHeader.GetHeaderStructSize();
            ushort subStructCount = sr.Read<ushort>();
            for (int s = 0; s < subStructCount; s++)
            {
                ushort subObjectCount = sr.Read<ushort>();
                var set = new List<CGPRSubObject>();
                for (int i = 0; i < subObjectCount; i++)
                {
                    set.Add(ReadSubObject(sr, this));
                }
                subObjectsList.Add(set);
            }
            CheckEndParse(sr, position);
        }
    }
    public class CGPRMultiPropertyArray_SubObject : CGPRSubObject
    {
        public List<List<CGPRSubObject>> subObjectsList = new List<List<CGPRSubObject>>();

        public CGPRMultiPropertyArray_SubObject() { }
        public CGPRMultiPropertyArray_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position - mainHeader.GetHeaderStructSize();
            ushort subStructCount = sr.Read<ushort>();
            for (int s = 0; s < subStructCount; s++)
            {
                ushort subObjectCount = sr.Read<ushort>();
                var set = new List<CGPRSubObject>();
                for (int i = 0; i < subObjectCount; i++)
                {
                    set.Add(ReadProperty(sr, this));
                }
                subObjectsList.Add(set);
            }
            CheckEndParse(sr, position);
        }
    }
    public class CGPRUint32_SubObject : CGPRSubObject
    {
        public uint uint_00;

        public CGPRUint32_SubObject() { }

        public CGPRUint32_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            uint_00 = sr.Read<uint>();
        }
    }
    public class CGPRUint32x2_SubObject : CGPRSubObject
    {
        public uint uint_00;
        public uint uint_04;

        public CGPRUint32x2_SubObject() { }

        public CGPRUint32x2_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            uint_00 = sr.Read<uint>();
            uint_04 = sr.Read<uint>();
        }
    }
    public class CGPRUint64_SubObject : CGPRSubObject
    {
        public ulong ulong_00;

        public CGPRUint64_SubObject() { }
        public CGPRUint64_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            ulong_00 = sr.Read<ulong>();
        }
    }
    public class CGPRVector3_SubObject : CGPRSubObject
    {
        public Vector3 vec3_00;
        public CGPRVector3_SubObject() { }
        public CGPRVector3_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            vec3_00 = sr.Read<Vector3>();
        }
    }
    public class CGPRVector4_SubObject : CGPRSubObject
    {
        public Vector4 vec4_00;
        public CGPRVector4_SubObject() { }
        public CGPRVector4_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            vec4_00 = sr.Read<Vector4>();
        }
    }
    public class CGPRMatrix4x3_SubObject : CGPRSubObject
    {
        public Matrix4x4 mat;

        public CGPRMatrix4x3_SubObject() { }

        public CGPRMatrix4x3_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            mat = new Matrix4x4(sr.Read<float>(), sr.Read<float>(), sr.Read<float>(), 0,
                                sr.Read<float>(), sr.Read<float>(), sr.Read<float>(), 0,
                                sr.Read<float>(), sr.Read<float>(), sr.Read<float>(), 0,
                                sr.Read<float>(), sr.Read<float>(), sr.Read<float>(), 0);
        }
    }

    public class CGPRString_SubObject : CGPRSubObject
    {
        public BPStringMini dataString;
        public CGPRString_SubObject() { }
        public CGPRString_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            dataString = new BPStringMini(sr, mainHeader.era);
        }
    }
    public class CGPRCountedStringArray_SubObject : CGPRSubObject
    {
        public List<string> strings = new List<string>();
        public CGPRCountedStringArray_SubObject() { }
        public CGPRCountedStringArray_SubObject(BufferedStreamReaderBE<MemoryStream> sr, CGPRCommonHeader common)
        {
            mainHeader = common;
            var position = sr.Position;
            var stringCount = sr.Read<ushort>();
            for (int i = 0; i < stringCount; i++)
            {
                var strLen = sr.Read<byte>();
                strings.Add(sr.ReadCStringSeek(strLen));
            }
            CheckEndParse(sr, position);
        }
    }
}
