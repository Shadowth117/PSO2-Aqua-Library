namespace AquaModelLibrary.Data.BluePoint.CGPR
{
    public class CGPRBaseObject
    {
        public CGPRBaseObject parent = null;
        public CGPRCommonHeader mainHeader;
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
    }
}
