using AquaModelLibrary.Helpers.Readers;

namespace AquaModelLibrary.Data.BluePoint.CGPR
{
    public class CGPREndObject
    {
        public uint id;
        public byte[] guid;
        public uint unkInt0;
        public uint unkInt1;
        public byte flagsByte;
        public uint hashId;
        public CGPRSubObject subObject;

        public CGPREndObject() { }

        public CGPREndObject(BufferedStreamReaderBE<MemoryStream> sr, BPEra newEra)
        {
            id = sr.Read<uint>();
            guid = sr.ReadBytesSeek(0x10);
            unkInt0 = sr.Read<uint>();
            unkInt1 = sr.Read<uint>();
            flagsByte = sr.Read<byte>();
            hashId = sr.Read<uint>();
            subObject = CGPRSubObject.ReadSubObject(sr, newEra);
        }
    }
}
