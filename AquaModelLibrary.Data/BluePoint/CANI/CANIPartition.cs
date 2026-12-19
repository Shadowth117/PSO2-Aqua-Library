using AquaModelLibrary.Data.BluePoint.CANI.DataGroups;

namespace AquaModelLibrary.Data.BluePoint.CANI
{
    public class CANIPartition
    {
        public List<CANIStaticGroup> staticGroups = new();
        public List<CANIGroupSet> groupSets = new();
        public CANIPartition() { }
    }

    public class CANIGroupSet
    {
        public CANIFrameInfo frameInfo = null;
        public List<CANIBonePaletteGroup> bonePaletteGroups = new();
        public List<CANIDynamicGroup> quantInfoList = new();
        public CANIDynamicGroup infoB = null;
        public CANIMorphGroup morphGroup = null;
        public CANIFrameInfo morphFrameInfo = null;
    }
}
