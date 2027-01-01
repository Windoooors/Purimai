#if UNITY_IOS
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace Editor
{
    public static class PostProcessIOS
    {
        private const string UtiAdx = "org.setchin.purimai.adx";
        private const string UtiPuriskin = "org.setchin.purimai.puriskin";
        private const string UtiZip = "public.zip-archive";
        private const string UtiPkwareZip = "com.pkware.zip-archive";

        private const string MimeAdx = "application/x-purimai-adx";
        private const string MimePuriskin = "application/x-purimai-skin";

        [PostProcessBuild(1000)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS)
                return;

            var plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            var root = plist.root;

            root.SetBoolean("UIApplicationSupportsGameMode", true);
            root.SetBoolean("UIRequiresFullScreen", true);
            root.SetBoolean("UIFileSharingEnabled", true);
            root.SetBoolean("LSSupportsOpeningDocumentsInPlace", true);
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            if (root.values.ContainsKey("UIApplicationSceneManifest"))
            {
                var sceneManifest = root["UIApplicationSceneManifest"].AsDict();
                sceneManifest.SetBoolean("UIApplicationSupportsMultipleScenes", false);
            }
            else
            {
                var sceneManifest = root.CreateDict("UIApplicationSceneManifest");
                sceneManifest.SetBoolean("UIApplicationSupportsMultipleScenes", false);
            }

            ConfigureExportedTypeDeclarations(root);
            ConfigureDocumentTypes(root);

            File.WriteAllText(plistPath, plist.WriteToString());

            AddFrameworkDependencies(pathToBuiltProject);

            Debug.Log("Info.plist Modification Completed.");
        }

        private static void ConfigureExportedTypeDeclarations(PlistElementDict root)
        {
            var exportedTypes = GetOrCreateArray(root, "UTExportedTypeDeclarations");
            var managedIds = new HashSet<string> { UtiAdx, UtiPuriskin };

            exportedTypes.values.RemoveAll(elem =>
            {
                var dict = elem as PlistElementDict;
                return dict != null &&
                       dict.values.TryGetValue("UTTypeIdentifier", out var idElem) &&
                       managedIds.Contains(idElem.AsString());
            });

            AddExportedType(
                exportedTypes,
                UtiAdx,
                "Maimai Chart Package (.adx)",
                "adx",
                MimeAdx);

            AddExportedType(
                exportedTypes,
                UtiPuriskin,
                "Purimai Skin Package (.puriskin)",
                "puriskin",
                MimePuriskin);
        }

        private static void AddExportedType(
            PlistElementArray exportedTypes,
            string identifier,
            string description,
            string extension,
            string mimeType)
        {
            var typeDict = exportedTypes.AddDict();
            typeDict.SetString("UTTypeIdentifier", identifier);
            typeDict.SetString("UTTypeDescription", description);

            var conformsTo = typeDict.CreateArray("UTTypeConformsTo");
            conformsTo.AddString("public.data");
            conformsTo.AddString("public.archive");
            conformsTo.AddString(UtiZip);
            conformsTo.AddString(UtiPkwareZip);

            var tagSpec = typeDict.CreateDict("UTTypeTagSpecification");
            var extensions = tagSpec.CreateArray("public.filename-extension");
            extensions.AddString(extension);

            var mimeTypes = tagSpec.CreateArray("public.mime-type");
            mimeTypes.AddString(mimeType);
        }

        private static void ConfigureDocumentTypes(PlistElementDict root)
        {
            var docTypes = GetOrCreateArray(root, "CFBundleDocumentTypes");
            var managedNames = new HashSet<string>
            {
                "Maimai Chart Package",
                "Purimai Skin Package",
                "ZIP Archive"
            };

            docTypes.values.RemoveAll(elem =>
            {
                var dict = elem as PlistElementDict;
                return dict != null &&
                       dict.values.TryGetValue("CFBundleTypeName", out var nameElem) &&
                       managedNames.Contains(nameElem.AsString());
            });

            AddDocumentType(docTypes, "Maimai Chart Package", UtiAdx);
            AddDocumentType(docTypes, "Purimai Skin Package", UtiPuriskin);
            AddDocumentType(docTypes, "ZIP Archive", UtiZip, UtiPkwareZip);
        }

        private static void AddDocumentType(
            PlistElementArray docTypes,
            string typeName,
            params string[] contentTypes)
        {
            var docDict = docTypes.AddDict();
            docDict.SetString("CFBundleTypeName", typeName);
            docDict.SetString("CFBundleTypeRole", "Viewer");
            docDict.SetString("LSHandlerRank", "Alternate");

            var itemTypes = docDict.CreateArray("LSItemContentTypes");
            foreach (var contentType in contentTypes)
                itemTypes.AddString(contentType);
        }

        private static PlistElementArray GetOrCreateArray(PlistElementDict dict, string key)
        {
            return dict.values.TryGetValue(key, out var existing) && existing is PlistElementArray array
                ? array
                : dict.CreateArray(key);
        }

        private static void AddFrameworkDependencies(string pathToBuiltProject)
        {
            var pbxPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            if (!File.Exists(pbxPath))
                return;

            var pbxProject = new PBXProject();
            pbxProject.ReadFromFile(pbxPath);

            var frameworkTarget = pbxProject.GetUnityFrameworkTargetGuid();
            if (!string.IsNullOrEmpty(frameworkTarget))
            {
                pbxProject.AddFrameworkToProject(frameworkTarget, "UniformTypeIdentifiers.framework", false);
                pbxProject.WriteToFile(pbxPath);
            }
        }
    }
}
#endif
