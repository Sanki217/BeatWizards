using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace BeatWizards.Editor
{
    // Local, editor-only command file for repeatable validation when this project is already open.
    // No network endpoint and no runtime dependency. Commands are deliberately explicit.
    [InitializeOnLoad]
    public static class EditorAutomation
    {
        private static double nextCheck;
        static EditorAutomation(){EditorApplication.update+=Poll;}
        private static void Poll()
        {
            if(EditorApplication.timeSinceStartup<nextCheck||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            nextCheck=EditorApplication.timeSinceStartup+1;
            string path="Validation/editor-command.txt";if(!File.Exists(path))return;
            string command=File.ReadAllText(path).Trim();File.Delete(path);
            try
            {
                switch(command)
                {
                    case "setup":PrototypeSetup.CreateMissing();break;
                    case "open":EditorSceneManager.OpenScene(PrototypeSetup.ScenePath);break;
                    case "play":EditorSceneManager.OpenScene(PrototypeSetup.ScenePath);EditorApplication.isPlaying=true;break;
                    case "stop":EditorApplication.isPlaying=false;break;
                    case "build":PrototypeSetup.BuildWindows();break;
                    case "prepare-batch":
                        if(EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the current scene before preparing batch validation.");
                        ConfigurePlayer();AssetDatabase.SaveAssets();EditorApplication.Exit(0);break;
                    default:throw new InvalidOperationException("Unknown Beat Wizards editor command");
                }
                File.WriteAllText("Validation/editor-command-result.txt",command+": completed");
            }
            catch(Exception exception){File.WriteAllText("Validation/editor-command-result.txt",command+": "+exception);Debug.LogException(exception);}
        }
        public static void ConfigurePlayer()
        {
            PlayerSettings.productName="Beat Wizards";
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            SerializedObject settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            SerializedProperty input=settings.FindProperty("activeInputHandler");input.intValue=1;settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
