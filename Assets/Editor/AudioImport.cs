using UnityEngine;
using UnityEditor;
class AudioImport : AssetPostprocessor {
 void OnPreprocessAudio(){
  if(!assetPath.Contains("/RRMusic/"))return;
  var importer=(AudioImporter)assetImporter;
  var s=importer.defaultSampleSettings;
  s.loadType=AudioClipLoadType.CompressedInMemory;s.compressionFormat=AudioCompressionFormat.Vorbis;s.quality=.66f;s.preloadAudioData=true;
  importer.defaultSampleSettings=s;importer.loadInBackground=true;
 }
}

