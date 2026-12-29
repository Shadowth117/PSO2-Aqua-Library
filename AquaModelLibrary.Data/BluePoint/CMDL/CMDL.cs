using AquaModelLibrary.Data.BluePoint.CGPR;
using AquaModelLibrary.Helpers.Readers;

namespace AquaModelLibrary.Data.BluePoint.CMDL
{
    /// <summary>
    /// Special CGPRObject based files that contain model information
    /// </summary>
    public class CMDL
    {
        public bool wasCompressed = false;
        public CGPRObject mainObject = null;
        public CGPRObject secondObject = null;
        public CFooter footer;

        public CMDL()
        {

        }

        public CMDL(byte[] file)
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
            sr.Seek(sr.BaseStream.Length - 0xC, SeekOrigin.Begin);
            footer = sr.Read<CFooter>();
            sr.Seek(0x0, SeekOrigin.Begin);
            mainObject = new CGPRObject(sr, footer.version == 0x77 ? BPEra.DemonsSouls : BPEra.SOTC);
            secondObject = new CGPRObject(sr, mainObject.era);
        }

        public List<string> GetCMeshReferences()
        {
            List<string> cmeshReferences = new List<string>();
            switch (mainObject.mainHeader.magic)
            {
                case (uint)CMDLMagic.SOTC:
                case (uint)CMDLMagic.DeSR:
                    foreach (var obj in mainObject.subObjects)
                    {
                        if (obj.DeSmagic == CGPRDeSSubMagic.x8259284A || obj.SOTCmagic == CGPRSOTCSubMagic.x0AF1EECC)
                        {
                            foreach (var set in ((CGPRMultiSubObjectArray_SubObject)obj).subObjectsList)
                            {
                                foreach(var setpiece in set.subObjects)
                                {
                                    switch (setpiece.DeSmagic)
                                    {
                                        case CGPRDeSSubMagic.Mesh:
                                            cmeshReferences.Add(((CGPRString_SubObject)setpiece).dataString.str);
                                            break;
                                    }
                                    switch(setpiece.SOTCmagic)
                                    {
                                        case CGPRSOTCSubMagic.x68955D41:
                                            cmeshReferences.Add(((CGPRString_SubObject)setpiece).dataString.str);
                                            break;
                                    }
                                }
                            }
                        }
                    }
                    break;
                default:
                    throw new Exception("Unrecognized model type!");
            }

            return cmeshReferences;
        }

        public Dictionary<string, string> GetCMATMaterialMap()
        {
            Dictionary<string, string> cmatMap = new Dictionary<string, string>();
            switch (mainObject.mainHeader.magic)
            {
                case (uint)CMDLMagic.SOTC:
                case (uint)CMDLMagic.DeSR:
                    foreach(var obj in mainObject.subObjects)
                    {
                        if(obj.DeSmagic == CGPRDeSSubMagic.MaterialOverrideTable || obj.SOTCmagic == CGPRSOTCSubMagic.x256BD189)
                        {
                            foreach(var subObj in ((CGPRCountedSubObjectArray_SubObject)obj).subObjects)
                            {
                                if (subObj.DeSmagic == CGPRDeSSubMagic.Materials || subObj.SOTCmagic == CGPRSOTCSubMagic.x89DBCCD3)
                                {
                                    foreach (var set in ((CGPRMultiPropertyArray_SubObject)subObj).subObjectsList)
                                    {
                                        string matName = null;
                                        string matFile = null;
                                        foreach (var finalObj in set)
                                        {
                                            switch(finalObj.DeSmagic)
                                            {
                                                case CGPRDeSSubMagic.Material:
                                                    matName = ((CGPRString_SubObject)finalObj).dataString.str;
                                                    break;
                                                case CGPRDeSSubMagic.Asset:
                                                    matFile = ((CGPRString_SubObject)finalObj).dataString.str;
                                                    break;
                                            }
                                            switch (finalObj.SOTCmagic)
                                            {
                                                case CGPRSOTCSubMagic.xC317C885:
                                                    matName = ((CGPRString_SubObject)finalObj).dataString.str;
                                                    break;
                                                case CGPRSOTCSubMagic.x587568C3:
                                                    matFile = ((CGPRString_SubObject)finalObj).dataString.str;
                                                    break;
                                            }
                                        }
                                        cmatMap.Add(matName, matFile);
                                    }
                                }
                            }
                        }
                    }
                    break;
                default:
                    throw new Exception("Unrecognized model type!");
            }

            return cmatMap;
        }

        /// <summary>
        /// Only relevant for SOTC and most cmdls don't have this
        /// </summary>
        public string GetCPIDPath()
        {
            string cpidPath = null;
            foreach(var obj in (mainObject).subObjects)
            {
                if(obj.SOTCmagic == CGPRSOTCSubMagic.x56C23AA0)
                {
                    cpidPath = ((CGPRString_SubObject)obj).dataString.str;
                    break;
                }
            }

            return cpidPath;
        }

        /// <summary>
        /// Only relevant for SOTC and many cclms don't have one. Fewer still have both
        /// </summary>
        public void GetCCLMs(out string cclmPath, out string hqCclmPath)
        {
            cclmPath = null;
            hqCclmPath = null;
            foreach (var obj in (mainObject).subObjects)
            {
                switch(obj.SOTCmagic)
                {
                    case CGPRSOTCSubMagic.xF23E68B7:
                        cclmPath = ((CGPRString_SubObject)obj).dataString.str;
                        break;
                    case CGPRSOTCSubMagic.x733AC6C8:
                        hqCclmPath = ((CGPRString_SubObject)obj).dataString.str;
                        break;
                }
            }
        }
    }
}
