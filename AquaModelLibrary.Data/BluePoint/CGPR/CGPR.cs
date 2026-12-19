using AquaModelLibrary.Helpers.Readers;

namespace AquaModelLibrary.Data.BluePoint.CGPR
{
    public class CGPR
    {
        public bool wasCompressed = false;
        public BPEra era;
        public List<CGPRObject> objects = new List<CGPRObject>();
        public List<CGPRMetadata> metadataList = new List<CGPRMetadata>();
        public CFooter cfooter;
        public int cgprObjCount;
        public int int_04; //For 0 count cgpr
        public long taggedEnd;

        public CGPR()
        {

        }
        public CGPR(byte[] file)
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
            var cgprObjCount = sr.Read<int>();
            var bookmark = sr.Position;

            //Read footer to get version
            sr.Seek(sr.BaseStream.Length - 0xC, SeekOrigin.Begin);
            cfooter = sr.Read<CFooter>();
            switch(cfooter.version)
            {
                case 0x86:
                    era = BPEra.DemonsSouls;
                    break;
                default:
                    era = BPEra.SOTC;
                    break;
            }
            sr.Seek(bookmark, SeekOrigin.Begin);

            //Read main objects
            for (int i = 0; i < cgprObjCount; i++)
            {
                objects.Add(new CGPRObject(sr, era));
            }
            taggedEnd = sr.Position;

            //Read metadata
            var metaDataCount = sr.Read<int>();
            for(int i = 0; i < metaDataCount; i++)
            {
                metadataList.Add(new CGPRMetadata(sr, era));
            }
        }
    }
}
