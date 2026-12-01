#nullable enable

using System;
using System.Runtime.CompilerServices;
using Unity.Loading;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

[assembly: InternalsVisibleTo("Lengthy.Editor")]

namespace Lengthy.Internal
{
    internal sealed partial class LengthyContent : ScriptableObject
    {
        internal const string DirectoryName = "jp.andantetribe.lengthy";
        internal const string AssetPath = "Packages/" + DirectoryName + "/Contents/LengthyContent.asset";

        [SerializeField]
        private StyleSheet _defaultStyleSheet = null!;

#if UNITY_EDITOR
        [AutoStaticsCleanup]
#endif
        private static LengthyContent? s_content;

        internal static StyleSheet GetDefaultStyleSheet()
        {
            if (s_content == null)
            {
                s_content = LoadContent();
            }
            return s_content._defaultStyleSheet;
        }

        private static LengthyContent LoadContent()
        {
#if UNITY_EDITOR
            var content = UnityEditor.AssetDatabase.LoadAssetAtPath<LengthyContent>(AssetPath);
            if (content == null || content._defaultStyleSheet == null)
            {
                throw new InvalidOperationException($"Missing Lengthy content or default stylesheet at {AssetPath}.");
            }
            return content;
#else
            return LoadPlayerContent();
#endif
        }

        private static LengthyContent LoadPlayerContent()
        {
#if UNITY_WEBGL
            const string root = "/vfs_streamingassets";
#else
            var root = Application.streamingAssetsPath;
#endif
            var directory = ContentLoadManager.RegisterContentDirectory(root + "/" + DirectoryName);
            try
            {
                var roots = ContentLoadManager.GetRootAssets<LengthyContent>(directory);
                if (roots.Length != 1 || roots[0]._defaultStyleSheet == null)
                {
                    throw new InvalidOperationException($"Missing default stylesheet in the {DirectoryName} content directory.");
                }

                Application.quitting += Unregister;
                return roots[0];
            }
            catch
            {
                ContentLoadManager.UnregisterContentDirectory(directory);
                throw;
            }

            void Unregister()
            {
                Application.quitting -= Unregister;
                s_content = null;
                ContentLoadManager.UnregisterContentDirectory(directory);
            }
        }
    }
}