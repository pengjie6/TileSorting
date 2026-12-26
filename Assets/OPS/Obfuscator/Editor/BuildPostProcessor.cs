#if UNITY_EDITOR

// System
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Unity
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;

// OPS bundled Cecil (namespace prefix is OPS.Mono.Cecil)
using OPS.Mono.Cecil;

namespace OPS.Obfuscator
{
    public class BuildPostProcessor : IPreprocessBuildWithReport, IFilterBuildAssemblies, IPostBuildPlayerScriptDLLs, IUnityLinkerProcessor, IPostprocessBuildWithReport
    {
        // Defines if an Obfuscation Process took place.
        private static bool hasObfuscated = false;

        // Unity 6000.7 compatibility fix:
        // When OPS injects NotObfuscatedCauseAttribute into the obfuscated assemblies, it leaves behind an unused
        // assembly reference to 'OPS.Obfuscator.Editor' (the editor-only plugin assembly). All actual type references
        // already point to the runtime assembly 'OPS.Obfuscator'. Unity 6000.7's IL2CPP resolves every assembly
        // reference up front and fails with MissingAssemblyException if the editor-only assembly cannot be found.
        // The unused reference is removed right after obfuscation, so OPS obfuscation stays fully enabled.
        private const string EditorOnlyObfuscatorAssemblyName = "OPS.Obfuscator.Editor";
        private static readonly string[] ObfuscatedPlayerAssemblies = new string[] { "Assembly-CSharp.dll", "Assembly-CSharp-firstpass.dll" };

        public int callbackOrder
        {
            get { return int.MaxValue; }
        }

        private static OPS.Obfuscator.Editor.Settings.Unity.Editor.EditorSettings PrepareEditorSettings()
        {
            OPS.Obfuscator.Editor.Settings.Unity.Editor.EditorSettings var_EditorSettings = new Editor.Settings.Unity.Editor.EditorSettings();

            return var_EditorSettings;
        }

        private static OPS.Obfuscator.Editor.Settings.Unity.Build.BuildSettings PrepareBuildSettings(BuildReport _Report)
        {
            OPS.Obfuscator.Editor.Settings.Unity.Build.BuildSettings var_BuildSettings = new Editor.Settings.Unity.Build.BuildSettings();
            var_BuildSettings.BuildTarget = UnityEditor.EditorUserBuildSettings.activeBuildTarget;
            var_BuildSettings.BuildTargetGroup = UnityEditor.EditorUserBuildSettings.selectedBuildTargetGroup;
            var_BuildSettings.UnityBuildReport = _Report;
            var_BuildSettings.IsIL2CPPBuild = PlayerSettings.GetScriptingBackend(UnityEditor.EditorUserBuildSettings.selectedBuildTargetGroup) == ScriptingImplementation.IL2CPP;
            var_BuildSettings.IsCompressed = !typeof(UnityEditor.EditorUserBuildSettings).GetMethod("GetCompressionType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { UnityEditor.EditorUserBuildSettings.selectedBuildTargetGroup }).ToString().Equals("None");
            var_BuildSettings.BuildIntoProject = (UnityEditor.EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneOSX && UnityEditor.EditorUserBuildSettings.GetPlatformSettings("OSXUniversal", "CreateXcodeProject").Equals("true"))
                || (UnityEditor.EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows && UnityEditor.EditorUserBuildSettings.GetPlatformSettings("Standalone", "CreateSolution").Equals("true"))
                || (UnityEditor.EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64 && UnityEditor.EditorUserBuildSettings.GetPlatformSettings("Standalone", "CreateSolution").Equals("true"))
                || (UnityEditor.EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneLinux64 && UnityEditor.EditorUserBuildSettings.GetPlatformSettings("Standalone", "CreateSolution").Equals("true"));

            return var_BuildSettings;
        }

        public void OnPreprocessBuild(BuildReport _Report)
        {
            // Settings
            OPS.Obfuscator.Editor.Settings.Unity.Editor.EditorSettings var_EditorSettings = PrepareEditorSettings();
            OPS.Obfuscator.Editor.Settings.Unity.Build.BuildSettings var_BuildSettings = PrepareBuildSettings(_Report);

            // Init
            OPS.Obfuscator.Editor.Obfuscator.Init();
            hasObfuscated = false;

            try
            {
                // Pre Build
                OPS.Obfuscator.Editor.Obfuscator.Singleton.PreBuild(var_EditorSettings, var_BuildSettings);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError("[OPS] Error: " + e.ToString());
            }
        }

        public string[] OnFilterAssemblies(BuildOptions _BuildOptions, string[] _Assemblies)
        {
			// Return all assemblies - Filtered with build.
			return _Assemblies;
        }

        public void OnPostBuildPlayerScriptDLLs(BuildReport _Report)
        {
            if (!hasObfuscated)
            {
                if (BuildPipeline.isBuildingPlayer && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    try
                    {
                        UnityEditor.EditorApplication.LockReloadAssemblies();

                        // Settings
                        OPS.Obfuscator.Editor.Settings.Unity.Editor.EditorSettings var_EditorSettings = PrepareEditorSettings();
                        OPS.Obfuscator.Editor.Settings.Unity.Build.BuildSettings var_BuildSettings = PrepareBuildSettings(_Report);

                        // Obfuscate
                        OPS.Obfuscator.Editor.Obfuscator.Singleton.PostAssemblyBuild(var_EditorSettings, var_BuildSettings);
                        hasObfuscated = true;

                        // Unity 6000.7: drop the stray editor-only assembly reference from the obfuscated assemblies
                        RemoveStrayEditorAssemblyReferences();
                    }
                    catch (Exception e)
                    {
                        UnityEngine.Debug.LogError("[OPS] Error: " + e.ToString());
                    }
                    finally
                    {
                        UnityEditor.EditorApplication.UnlockReloadAssemblies();
                    }
                }
            }
        }

        /// <summary>
        /// Removes the unused reference to the editor-only 'OPS.Obfuscator.Editor' assembly from the obfuscated player
        /// assemblies. Runs right after OPS PostAssemblyBuild, while the assemblies are in the staging area consumed by
        /// UnityLinker / IL2CPP. The reference is kept if any TypeRef or ExportedType actually uses it.
        /// </summary>
        private static void RemoveStrayEditorAssemblyReferences()
        {
            string managedDir = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "StagingArea", "Data", "Managed");
            if (!Directory.Exists(managedDir))
            {
                UnityEngine.Debug.LogWarning("[OPS] Staging area not found, skip editor-only reference cleanup: " + managedDir);
                return;
            }

            // Resolver search dirs so Cecil can resolve enum types (e.g. DOTween enums) while rewriting metadata.
            DefaultAssemblyResolver assemblyResolver = new DefaultAssemblyResolver();
            assemblyResolver.AddSearchDirectory(managedDir);
            string playerScriptAssemblies = Path.Combine(Directory.GetCurrentDirectory(), "Library", "Bee", "PlayerScriptAssemblies");
            if (Directory.Exists(playerScriptAssemblies))
            {
                assemblyResolver.AddSearchDirectory(playerScriptAssemblies);
            }
            string scriptAssemblies = Path.Combine(Directory.GetCurrentDirectory(), "Library", "ScriptAssemblies");
            if (Directory.Exists(scriptAssemblies))
            {
                assemblyResolver.AddSearchDirectory(scriptAssemblies);
            }

            foreach (string fileName in ObfuscatedPlayerAssemblies)
            {
                string assemblyPath = Path.Combine(managedDir, fileName);
                if (!File.Exists(assemblyPath))
                {
                    continue;
                }

                string tempPath = assemblyPath + ".opsfix";
                bool changed = false;

                try
                {
                    using (AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(assemblyPath, new ReaderParameters
                    {
                        AssemblyResolver = assemblyResolver,
                        ReadingMode = ReadingMode.Immediate
                    }))
                    {
                        ModuleDefinition module = assembly.MainModule;
                        List<AssemblyNameReference> strayReferences = new List<AssemblyNameReference>();

                        foreach (AssemblyNameReference reference in module.AssemblyReferences)
                        {
                            if (reference.Name != EditorOnlyObfuscatorAssemblyName)
                            {
                                continue;
                            }

                            bool isUsed = false;

                            foreach (TypeReference typeReference in module.GetTypeReferences())
                            {
                                AssemblyNameReference scope = typeReference.Scope as AssemblyNameReference;
                                if (scope != null && scope.Name == reference.Name)
                                {
                                    isUsed = true;
                                    break;
                                }
                            }

                            if (!isUsed)
                            {
                                foreach (ExportedType exportedType in module.ExportedTypes)
                                {
                                    AssemblyNameReference scope = exportedType.Scope as AssemblyNameReference;
                                    if (scope != null && scope.Name == reference.Name)
                                    {
                                        isUsed = true;
                                        break;
                                    }
                                }
                            }

                            if (isUsed)
                            {
                                UnityEngine.Debug.LogWarning("[OPS] " + fileName + " still uses " + EditorOnlyObfuscatorAssemblyName + "; keeping the assembly reference.");
                            }
                            else
                            {
                                strayReferences.Add(reference);
                            }
                        }

                        if (strayReferences.Count > 0)
                        {
                            foreach (AssemblyNameReference reference in strayReferences)
                            {
                                module.AssemblyReferences.Remove(reference);
                            }

                            if (File.Exists(tempPath))
                            {
                                File.Delete(tempPath);
                            }

                            // Write to a temp file first; the loaded assembly still backs the original file.
                            assembly.Write(tempPath);
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        File.Copy(tempPath, assemblyPath, true);
                        UnityEngine.Debug.Log("[OPS] Removed unused editor-only assembly reference '" + EditorOnlyObfuscatorAssemblyName + "' from " + fileName + " (Unity 6 IL2CPP compatibility).");
                    }
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogError("[OPS] Failed to clean up editor-only assembly reference in " + fileName + ": " + e.ToString());
                }
                finally
                {
                    try
                    {
                        if (File.Exists(tempPath))
                        {
                            File.Delete(tempPath);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        public string GenerateAdditionalLinkXmlFile(BuildReport _Report, UnityLinkerBuildPipelineData _Data)
        {
            if (hasObfuscated)
            {
                try
                {
                    // Settings
                    OPS.Obfuscator.Editor.Settings.Unity.Editor.EditorSettings var_EditorSettings = PrepareEditorSettings();
                    OPS.Obfuscator.Editor.Settings.Unity.Build.BuildSettings var_BuildSettings = PrepareBuildSettings(_Report);

                    // Post Build
                    OPS.Obfuscator.Editor.Obfuscator.Singleton.PostAssetsBuild(var_EditorSettings, var_BuildSettings);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogError("[OPS] Error: " + e.ToString());
                }
            }

            return null;
        }

#if UNITY_2021_2_OR_NEWER
#else
        public void OnBeforeRun(BuildReport report, UnityLinkerBuildPipelineData data)
        {
        }

        public void OnAfterRun(BuildReport report, UnityLinkerBuildPipelineData data)
        {
        }
#endif

        public void OnPostprocessBuild(BuildReport _Report)
        {
            if (hasObfuscated)
            {
                try
                {
                    // Settings
                    OPS.Obfuscator.Editor.Settings.Unity.Editor.EditorSettings var_EditorSettings = PrepareEditorSettings();
                    OPS.Obfuscator.Editor.Settings.Unity.Build.BuildSettings var_BuildSettings = PrepareBuildSettings(_Report);

                    // Post Build
                    OPS.Obfuscator.Editor.Obfuscator.Singleton.PostBuild(var_EditorSettings, var_BuildSettings);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogError("[OPS] Error: " + e.ToString());
                }
            }
        }
    }
}
#endif