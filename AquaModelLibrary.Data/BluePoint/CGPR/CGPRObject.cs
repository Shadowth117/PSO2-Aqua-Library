using AquaModelLibrary.Helpers.Readers;

namespace AquaModelLibrary.Data.BluePoint.CGPR
{
    public class CGPRObject : CGPRBaseObject
    {
        public CGPRCommonHeader mainHeader;
        public List<CGPRSubObject> subObjects = new List<CGPRSubObject>();
        public List<CGPREndObject> endObjects0 = new List<CGPREndObject>();
        public List<CGPREndObject> endObjects1 = new List<CGPREndObject>();
        public byte[] endBytes = null;

        public BPEra era
        {
            get
            {
                return mainHeader.era;
            }
            set
            {
                mainHeader.era = value;
            }
        }
        public CGPRDeSMagic desMagic 
        { 
          get {
                return (CGPRDeSMagic)mainHeader.magic;
              } 
          set {
                mainHeader.magic = (uint)value;
            }
        }
        public CGPRSOTCMagic sotcMagic
        {
            get
            {
                return (CGPRSOTCMagic)mainHeader.magic;
            }
            set
            {
                mainHeader.magic = (uint)value;
            }
        }

        public CGPRObject() { }

        public CGPRObject(BufferedStreamReaderBE<MemoryStream> sr, BPEra currentEra)
        {
            if(sr.Peek<uint>() == 0)
            {
                mainHeader = new CGPRCommonHeader(0, new CLength(0, currentEra));
                sr.Read<uint>();
                return;
            }
            mainHeader = new CGPRCommonHeader(sr, currentEra);
            long mainPayloadEnd = mainHeader.position + mainHeader.GetLengthWithHeaderLength();
            switch (currentEra)
            {
                case BPEra.DemonsSouls:
                    switch (desMagic)
                    {
                        case CGPRDeSMagic.ModelData:
                            ReadSubObjectsWithCount(sr);
                            return;
                        case CGPRDeSMagic.TouchActivator:
                        case CGPRDeSMagic.TouchSensor:
                        case CGPRDeSMagic.SoundAmbient:
                            ReadSubObjectAndPropertyContainer(sr, mainPayloadEnd);
                            return;
                        default: //Yes every object but a handful does this
                            ReadSubObjectsWithoutCount(sr, mainPayloadEnd);
                            return;
                    }
                case BPEra.SOTC:
                    switch(sotcMagic)
                    {
                        case CGPRSOTCMagic.xFBAD9897:
                            ReadSubObjectsWithCount(sr);
                            return;
                    }
                    break;
            }

        }

        private void ReadEndSection(BufferedStreamReaderBE<MemoryStream> sr, long end)
        {
            int remaining = (int)(end - sr.Position);
            if (remaining < 8)
            {
                endBytes = sr.ReadBytesSeek(remaining);
                return;
            }
            var count0 = sr.Read<int>();
            for(int i = 0; i < count0; i++)
            {
                endObjects0.Add(new CGPREndObject(sr, era));
            }
            //Try to read second end object set if there's enough room
            if(sr.Position + 4 <= end)
            {
                var count1 = sr.Read<int>();
                for (int i = 0; i < count1; i++)
                {
                    endObjects1.Add(new CGPREndObject(sr, era));
                }
            }
            sr.Seek(end, SeekOrigin.Begin);
        }

        private void ReadSubObjectAndPropertyContainer(BufferedStreamReaderBE<MemoryStream> sr, long end)
        {
            throw new NotImplementedException();
            //This subObject should always be an evaluator subobject 
            subObjects.Add(CGPRSubObject.ReadSubObject(sr, era));
            if (sr.Position < end)
            {
                ReadEndSection(sr, end);
            }
        }

        private void ReadSubObjectsWithCount(BufferedStreamReaderBE<MemoryStream> sr)
        {
            //DeSR stores the sub object count as a little endian ushort
            var count = sr.Read<short>();
            for (int i = 0; i < count; i++)
            {
                subObjects.Add(CGPRSubObject.ReadSubObject(sr, era));
            }
        }

        private void ReadSubObjectsWithoutCount(BufferedStreamReaderBE<MemoryStream> sr, long end)
        {
            while (sr.Position < end)
            {
                long start = sr.Position;
                int remaining = (int)(end - start);

                //If we run into a valid CLength here, we can assume we've hit the end section, otherwise we continue
                var testLen = new CLength(sr, era);
                if (subObjects.Count > 0 && remaining >= 1 && start + testLen.GetTrueLengthPlusStructSize() == end)
                {
                    ReadEndSection(sr, end);
                    break;
                }
                sr.Seek(start, SeekOrigin.Begin);

                //Account for objects like Collision which can have weird trailing bytes.
                if (remaining < 4)
                {
                    endBytes = sr.ReadBytesSeek(remaining);
                    break;
                }

                subObjects.Add(CGPRSubObject.ReadSubObject(sr, era));
            }
        }
    }

    public class CGPRCommonHeader
    {
        public BPEra era
        {
            get 
            { 
                return length.era; 
            }
            set
            {
                length.era = value;
            }
        }

        public long position;
        public uint magic;
        private CLength length;

        public CGPRCommonHeader() { }
        public CGPRCommonHeader(uint newMagic, CLength len) 
        {
            var magicBytes = BitConverter.GetBytes(magic);
            magic = newMagic;
            length = len;
        }
        public CGPRCommonHeader(BufferedStreamReaderBE<MemoryStream> sr, BPEra newEra)
        {
            position = sr.Position;
            magic = sr.ReadBE<uint>();
            length = new CLength(sr, newEra);
        }

        public int GetTrueLength()
        {
            return length.GetTrueLength();
        }

        public int GetLengthWithHeaderLength()
        {
            return GetTrueLength() + GetHeaderStructSize();
        }

        public int GetHeaderStructSize()
        {
            return 4 + length.GetCLengthStructSize();
        }
    }
}
