using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoAndTheBells.Editor
{
    public static class CatDeathAssets
    {
        [MenuItem("Ho & Grão/Atualizar animações de morte")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            foreach(string path in new[]{CatNpcAssets.ModelPath,NeedleCatAssets.Model})
            {
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=true;
                var clips=importer.defaultClipAnimations;
                if(clips.Length!=9 || !clips.Any(c=>c.name=="Die"))throw new InvalidOperationException("Esperados nove clips incluindo Die: "+path);
                foreach(var clip in clips)
                {
                    clip.loopTime=clip.name!="Die" && clip.name!="Hit" && !clip.name.EndsWith("_Jump") && !clip.name.EndsWith("_DoubleJump");
                    clip.loopPose=clip.loopTime;clip.lockRootRotation=clip.lockRootHeightY=clip.lockRootPositionXZ=true;clip.keepOriginalPositionY=true;
                }
                importer.clipAnimations=clips;importer.SaveAndReimport();
            }
            var controller=CatNpcAssets.Prepare();
            var needle=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(NeedleCatAssets.Controller);
            needle.runtimeAnimatorController=controller;
            var clipsByName=AssetDatabase.LoadAllAssetsAtPath(NeedleCatAssets.Model).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToDictionary(c=>c.name);
            var replacements=new List<KeyValuePair<AnimationClip,AnimationClip>>();needle.GetOverrides(replacements);
            needle.ApplyOverrides(replacements.Select(p=>new KeyValuePair<AnimationClip,AnimationClip>(p.Key,clipsByName[p.Key.name])).ToList());
            EditorUtility.SetDirty(needle);
            CombatArtwork.Headless(false);CombatArtwork.Headless(true);AssetDatabase.SaveAssets();
        }
    }
}
