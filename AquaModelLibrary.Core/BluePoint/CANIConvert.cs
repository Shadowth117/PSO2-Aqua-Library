using AquaModelLibrary.Data.BlueDragon;
using AquaModelLibrary.Data.BluePoint.CANI;
using AquaModelLibrary.Data.BluePoint.CSKL;
using AquaModelLibrary.Data.PSO2.Aqua;
using AquaModelLibrary.Data.PSO2.Aqua.AquaMotionData;
using System.Numerics;
using static AquaModelLibrary.Data.PSO2.Aqua.AquaMotion;

namespace AquaModelLibrary.Core.BluePoint
{
    public class CANIConvert
    {
        public static AquaMotion CANIToAquaMotion(CSKL cskl, CANI cani, int meshCount)
        {
            cani.GetAnimData(cskl, out var posDict, out var rotDict, out var sclDict, out var morphDict);

            var aqm = new AquaMotion();
            aqm.moHeader.variant = MotionConstants.stdAnim;
            aqm.moHeader.endFrame = cani.header.hdrStruct.frameCount0 - 1;
            aqm.moHeader.frameSpeed = cani.header.hdrStruct.fps;
            aqm.moHeader.unkInt0 = 0x2;
            aqm.moHeader.testString.SetString("test");

            if(cskl.names.morphTargetNames != null)
            {
                for (int i = 0; i < meshCount; i++)
                {
                    var keyDataList = new List<MorphKeyData>();
                    foreach (var key in morphDict.Keys)
                    {
                        MorphKeyData kd = new();
                        kd.channelName = $"morph_{key}";
                        if (cskl.names.morphTargetNames.names.Count > key)
                        {
                            kd.channelName = cskl.names.morphTargetNames.names[key];
                        }
                        kd.weightKeyFrames.AddRange(morphDict[key]);
                        for (int f = 0; f < morphDict[key].Count; f++)
                        {
                            kd.weightTimes.Add(f);
                        }
                        keyDataList.Add(kd);
                    }
                    aqm.morphKeyDataListList.Add(keyDataList);
                }
            }

            for(int i = 0; i < cskl.names.skeletonNames.names.Count; i++)
            {
                var keyData = new KeyData();
                keyData.mseg.nodeName.SetString(cskl.names.skeletonNames.names[i].Split('|')[^1]);
                keyData.mseg.nodeId = i;

                if (rotDict.ContainsKey(i))
                {
                    var key = new MKEY();
                    key.keyType = 2;
                    key.dataType = 3;
                    for (int j = 0; j < rotDict[i].Count; j++)
                    {
                        key.vector4Keys.Add(new Vector4(rotDict[i][j].X, rotDict[i][j].Y, rotDict[i][j].Z, rotDict[i][j].W));
                        if (rotDict[i].Count > 1)
                        {
                            key.frameTimings.Add((uint)j * 0x10);
                        }
                    }
                    keyData.keyData.Add(key);
                }
                if (posDict.ContainsKey(i))
                {
                    var key = new MKEY();
                    key.keyType = 1;
                    key.dataType = 1;
                    for(int j = 0; j < posDict[i].Count; j++)
                    {
                        key.vector4Keys.Add(new Vector4(posDict[i][j].X, posDict[i][j].Y, posDict[i][j].Z, 0));
                        if (posDict[i].Count > 1)
                        {
                            key.frameTimings.Add((uint)j * 0x10);
                        }
                    }
                    keyData.keyData.Add(key);
                }
                if (sclDict.ContainsKey(i))
                {
                    var key = new MKEY();
                    key.keyType = 3;
                    key.dataType = 1;
                    for (int j = 0; j < sclDict[i].Count; j++)
                    {
                        key.vector4Keys.Add(new Vector4(sclDict[i][j].X, sclDict[i][j].Y, sclDict[i][j].Z, 0));
                        if (sclDict[i].Count > 1)
                        {
                            key.frameTimings.Add((uint)j * 0x10);
                        }
                    }
                    keyData.keyData.Add(key);
                }
                aqm.motionKeys.Add(keyData);
            }

            return aqm;
        }
    }
}
