using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class CampusPixels : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Campus", StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        // The ground mesh uses world-sized repeating tiles. Character and facade atlases clamp at their edges.
        string tile = Path.GetFileNameWithoutExtension(assetPath);
        if (tile == "window-circuits") importer.sRGBTexture = false;
        if (assetPath.StartsWith("Assets/Resources/CampusModel/", StringComparison.Ordinal) &&
            (tile == "photo-27" || tile == "photo-28" ||
                (tile.StartsWith("surface", StringComparison.Ordinal) &&
                 int.TryParse(tile.Substring(7), out int index) && index >= 11 && index <= 16))) {
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Repeat;
        }
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        // The facade atlases store window illumination in alpha. Preserve the wall colours at zero alpha.
        bool glassMask = assetPath.StartsWith("Assets/Resources/CampusModel/", StringComparison.Ordinal) &&
            (tile is "photo-20" or "photo-21" or "photo-23" or "photo-24");
        importer.alphaIsTransparency = !glassMask;
    }
}

public static class CampusBuild
{
    public const string ScenePath = "Assets/Scenes/Campus.unity";
    [MenuItem("Polytech/Build Web")]
    public static void Web()
    {
        var scene = File.Exists(ScenePath) ? EditorSceneManager.OpenScene(ScenePath) :
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!UnityEngine.Object.FindAnyObjectByType<CampusWorld>()) {
            new GameObject("Polytech Tycoon").AddComponent<CampusWorld>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.productName = "Polytech Tycoon";
        PlayerSettings.companyName = "Polytech Tycoon";
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.WebGL.template = "PROJECT:Polytech";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 640;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        AssetDatabase.SaveAssets();
        string output = Path.GetFullPath("../concepts/campus-map/unity");
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args,"-buildOutput");
        if (i>=0 && i+1<args.Length) output = Path.GetFullPath(args[i+1]);
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.WebGL,options=BuildOptions.None});
        if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(result.summary.result.ToString());
        File.Copy("Assets/Resources/Fonts/OFL.txt",Path.Combine(output,"FontLicense.txt"),true);
        File.Copy("ArtCredits.md", Path.Combine(output,"ArtCredits.txt"),true);
        File.Copy("Assets/Resources/CampusArt/title-logo.png",Path.Combine(output,"loading-wordmark.png"),true);
    }
}
