#if UNITY_ANDROID
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Editor
{
    public class PostProcessAndroid : IPostGenerateGradleAndroidProject
    {
        private const string AndroidNs = "http://schemas.android.com/apk/res/android";
        private const string ImportActivityClassName = "org.setchin.purimai.fileimport.PurimaiFileImportActivity";
        private const string LogShareProviderClassName = "org.setchin.purimai.fileimport.PurimaiLogShareProvider";
        private const string DefaultUnityActivityName = "com.unity3d.player.UnityPlayerActivity";

        private static readonly string[] SupportedExtensions =
        {
            "adx",
            "ADX",
            "puriskin",
            "PURISKIN",
            "zip",
            "ZIP"
        };

        private static readonly string[] ArchiveMimeTypes =
        {
            "application/zip",
            "application/x-zip-compressed",
            "application/x-zip",
            "application/x-purimai-adx",
            "application/x-purimai-skin",
            "application/vnd.purimai.adx",
            "application/vnd.purimai.puriskin"
        };

        private static readonly string[] ShareMimeTypes =
        {
            "application/zip",
            "application/x-zip-compressed",
            "application/octet-stream",
            "application/x-purimai-adx",
            "application/x-purimai-skin"
        };

        public int callbackOrder => 1000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifestPath = ResolveManifestPath(path);
            if (string.IsNullOrEmpty(manifestPath) || !File.Exists(manifestPath))
            {
                Debug.LogError($"[PostProcessAndroid] Could not locate AndroidManifest.xml from path: {path}");
                return;
            }

            var supportsPathSuffix = SupportsPathSuffix(path);

            var doc = new XmlDocument();
            doc.Load(manifestPath);

            var activityElem = FindMainUnityActivity(doc);
            if (activityElem == null)
            {
                Debug.LogError($"[PostProcessAndroid] Could not find main Unity activity in {manifestPath}");
                return;
            }

            SetAndroidAttribute(doc, activityElem, "name", ImportActivityClassName);
            SetAndroidAttribute(doc, activityElem, "exported", "true");

            RemoveExistingImportFilters(activityElem);

            activityElem.AppendChild(CreateArchiveMimeViewFilter(doc));
            activityElem.AppendChild(CreateExtensionViewFilter(doc, includeWildcardMime: true, supportsPathSuffix));
            activityElem.AppendChild(CreateExtensionViewFilter(doc, includeWildcardMime: false, supportsPathSuffix));
            activityElem.AppendChild(CreateShareStreamFilter(doc));

            EnsureLogShareProvider(doc);

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                Encoding = new UTF8Encoding(false)
            };

            using (var writer = XmlWriter.Create(manifestPath, settings))
            {
                doc.Save(writer);
            }

            Debug.Log($"[PostProcessAndroid] Configured file import activity and intent-filters in {manifestPath}");
        }

        private static string ResolveManifestPath(string gradleProjectPath)
        {
            var direct = Path.Combine(gradleProjectPath, "src", "main", "AndroidManifest.xml");
            if (File.Exists(direct))
                return direct;

            var parent = Directory.GetParent(gradleProjectPath);
            if (parent != null)
            {
                var unityLib = Path.Combine(parent.FullName, "unityLibrary", "src", "main", "AndroidManifest.xml");
                if (File.Exists(unityLib))
                    return unityLib;
            }

            return null;
        }

        private static bool SupportsPathSuffix(string gradleProjectPath)
        {
            var buildGradlePath = Path.Combine(gradleProjectPath, "build.gradle");
            if (!File.Exists(buildGradlePath))
                return true;

            try
            {
                var gradleText = File.ReadAllText(buildGradlePath);
                var match = Regex.Match(gradleText, @"compileSdk(?:Version)?\s*[=:]?\s*(\d+)");
                if (match.Success && int.TryParse(match.Groups[1].Value, out var compileSdk))
                    return compileSdk >= 31;
            }
            catch (Exception)
            {
            }

            return true;
        }

        private static XmlElement FindMainUnityActivity(XmlDocument doc)
        {
            var activities = doc.GetElementsByTagName("activity");
            XmlElement fallback = null;

            foreach (XmlNode node in activities)
            {
                if (node is not XmlElement elem)
                    continue;

                var nameAttr = elem.GetAttribute("name", AndroidNs);
                if (string.Equals(nameAttr, ImportActivityClassName, StringComparison.Ordinal) ||
                    string.Equals(nameAttr, DefaultUnityActivityName, StringComparison.Ordinal))
                {
                    fallback = elem;
                }

                foreach (XmlNode child in elem.ChildNodes)
                {
                    if (child is not XmlElement meta || !string.Equals(meta.Name, "meta-data", StringComparison.Ordinal))
                        continue;

                    if (string.Equals(meta.GetAttribute("name", AndroidNs), "unityplayer.UnityActivity", StringComparison.Ordinal) &&
                        string.Equals(meta.GetAttribute("value", AndroidNs), "true", StringComparison.OrdinalIgnoreCase))
                    {
                        return elem;
                    }
                }
            }

            return fallback;
        }

        private static void RemoveExistingImportFilters(XmlElement activityElem)
        {
            for (var i = activityElem.ChildNodes.Count - 1; i >= 0; i--)
            {
                if (activityElem.ChildNodes[i] is not XmlElement filter ||
                    !string.Equals(filter.Name, "intent-filter", StringComparison.Ordinal))
                {
                    continue;
                }

                var isViewOrSend = false;
                foreach (XmlNode child in filter.ChildNodes)
                {
                    if (child is not XmlElement action || !string.Equals(action.Name, "action", StringComparison.Ordinal))
                        continue;

                    var actionName = action.GetAttribute("name", AndroidNs);
                    if (actionName == "android.intent.action.VIEW" ||
                        actionName == "android.intent.action.SEND" ||
                        actionName == "android.intent.action.SEND_MULTIPLE")
                    {
                        isViewOrSend = true;
                        break;
                    }
                }

                if (isViewOrSend)
                    activityElem.RemoveChild(filter);
            }
        }

        private static XmlElement CreateArchiveMimeViewFilter(XmlDocument doc)
        {
            var filter = doc.CreateElement("intent-filter");
            AppendNamedElement(doc, filter, "action", "android.intent.action.VIEW");
            AppendNamedElement(doc, filter, "category", "android.intent.category.DEFAULT");
            AppendNamedElement(doc, filter, "category", "android.intent.category.BROWSABLE");

            AppendDataElement(doc, filter, "scheme", "content");
            AppendDataElement(doc, filter, "scheme", "file");

            foreach (var mime in ArchiveMimeTypes)
                AppendDataElement(doc, filter, "mimeType", mime);

            return filter;
        }

        private static XmlElement CreateExtensionViewFilter(
            XmlDocument doc,
            bool includeWildcardMime,
            bool supportsPathSuffix)
        {
            var filter = doc.CreateElement("intent-filter");
            AppendNamedElement(doc, filter, "action", "android.intent.action.VIEW");
            AppendNamedElement(doc, filter, "category", "android.intent.category.DEFAULT");
            AppendNamedElement(doc, filter, "category", "android.intent.category.BROWSABLE");

            AppendDataElement(doc, filter, "scheme", "content");
            AppendDataElement(doc, filter, "scheme", "file");
            AppendDataElement(doc, filter, "host", "*");

            if (includeWildcardMime)
                AppendDataElement(doc, filter, "mimeType", "*/*");

            foreach (var ext in SupportedExtensions)
            {
                if (supportsPathSuffix)
                    AppendDataElement(doc, filter, "pathSuffix", "." + ext);

                // Fallback patterns for API < 31 where PatternMatcher('.*') stops at intermediate dots
                var prefix = ".*";
                for (var dots = 0; dots < 6; dots++)
                {
                    AppendDataElement(doc, filter, "pathPattern", $"{prefix}\\.{ext}");
                    prefix += "\\..*";
                }
            }

            return filter;
        }

        private static XmlElement CreateShareStreamFilter(XmlDocument doc)
        {
            var filter = doc.CreateElement("intent-filter");
            AppendNamedElement(doc, filter, "action", "android.intent.action.SEND");
            AppendNamedElement(doc, filter, "action", "android.intent.action.SEND_MULTIPLE");
            AppendNamedElement(doc, filter, "category", "android.intent.category.DEFAULT");

            foreach (var mime in ShareMimeTypes)
                AppendDataElement(doc, filter, "mimeType", mime);

            return filter;
        }

        private static void AppendNamedElement(XmlDocument doc, XmlElement parent, string tagName, string value)
        {
            var elem = doc.CreateElement(tagName);
            SetAndroidAttribute(doc, elem, "name", value);
            parent.AppendChild(elem);
        }

        private static void AppendDataElement(XmlDocument doc, XmlElement parent, string attrName, string value)
        {
            var elem = doc.CreateElement("data");
            SetAndroidAttribute(doc, elem, attrName, value);
            parent.AppendChild(elem);
        }

        private static void EnsureLogShareProvider(XmlDocument doc)
        {
            if (doc.GetElementsByTagName("application").Item(0) is not XmlElement appElem)
                return;

            var toRemove = new System.Collections.Generic.List<XmlNode>();
            foreach (XmlNode child in appElem.ChildNodes)
            {
                if (child is XmlElement elem &&
                    elem.Name == "provider" &&
                    string.Equals(elem.GetAttribute("name", AndroidNs), LogShareProviderClassName, StringComparison.Ordinal))
                {
                    toRemove.Add(child);
                }
            }

            foreach (var node in toRemove)
                appElem.RemoveChild(node);

            var provider = doc.CreateElement("provider");
            SetAndroidAttribute(doc, provider, "name", LogShareProviderClassName);
            SetAndroidAttribute(doc, provider, "authorities", "${applicationId}.logshare");
            SetAndroidAttribute(doc, provider, "exported", "false");
            SetAndroidAttribute(doc, provider, "grantUriPermissions", "true");
            appElem.AppendChild(provider);
        }

        private static void SetAndroidAttribute(XmlDocument doc, XmlElement elem, string localName, string value)
        {
            var attr = doc.CreateAttribute("android", localName, AndroidNs);
            attr.Value = value;
            elem.SetAttributeNode(attr);
        }
    }
}
#endif
