using UnityEngine;
public partial class Rivals {
 // Use one filtered directional shadow per fragment. A second, unfiltered
 // depth pass used to darken soft edges and make the stripes visible again.
 int AtlasSize=>1024<<quality;
 int ShadowRange=>quality==0?88:quality==1?190:340;
 void SetSunShadows(){
  QualitySettings.shadows=ShadowQuality.All;
  QualitySettings.shadowProjection=ShadowProjection.StableFit;
  QualitySettings.shadowDistance=ShadowRange;
  QualitySettings.shadowCascades=quality==0?2:4;
  QualitySettings.shadowCascade2Split=.17f;
  QualitySettings.shadowCascade4Split=quality==1?
   new Vector3(.08f,.22f,.5f):new Vector3(.042f,.132f,.38f);
  QualitySettings.shadowResolution=quality==0?ShadowResolution.Medium:
   quality==1?ShadowResolution.High:ShadowResolution.VeryHigh;
  sun.shadowCustomResolution=AtlasSize;
  sun.shadows=LightShadows.Soft;
  sun.shadowBias=.19f;
  sun.shadowNormalBias=.44f;
 }
}
