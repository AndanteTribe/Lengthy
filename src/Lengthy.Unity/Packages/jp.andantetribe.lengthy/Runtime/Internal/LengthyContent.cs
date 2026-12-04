#nullable enable

using System;
using System.Runtime.CompilerServices;
using Unity.Loading;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

[assembly: InternalsVisibleTo("Lengthy.Editor")]
[assembly: InternalsVisibleTo("Lengthy.Tests")]

namespace Lengthy.Internal
{
    internal sealed partial class LengthyContent : ScriptableObject
    {
        internal const string DirectoryName = "jp.andantetribe.lengthy";
        internal const string AssetPath = "Packages/" + DirectoryName + "/Contents/LengthyContent.asset";

        [SerializeField]
        private Loadable<StyleSheet> _defaultStyleSheet = null!;

#if UNITY_EDITOR
        [AutoStaticsCleanup]
#endif
        private static LengthyContent? s_content;

        internal static StyleSheet GetDefaultStyleSheet()
        {
            if (s_content != null)
            {
                return s_content.LoadDefaultStyleSheet();
            }
#if UNITY_EDITOR
            var content = UnityEditor.AssetDatabase.LoadAssetAtPath<LengthyContent>(AssetPath);
            if (content == null)
            {
                throw new InvalidOperationException($"Missing Lengthy content at {AssetPath}.");
            }
            var sheet = content.LoadDefaultStyleSheet();
            s_content = content;
            return sheet;
#else
            return LoadPlayerStyleSheet();
#endif
        }

        private StyleSheet LoadDefaultStyleSheet()
        {
            if (_defaultStyleSheet == null || !_defaultStyleSheet.LoadableObjectId.IsValid)
            {
                throw new InvalidOperationException("Missing default stylesheet in " + AssetPath + ".");
            }
            var sheet = _defaultStyleSheet.Load();
            if (sheet == null)
            {
                throw new InvalidOperationException("Failed to load the default stylesheet from " + AssetPath + ".");
            }
            return sheet;
        }

        private static StyleSheet LoadPlayerStyleSheet()
        {
#if UNITY_WEBGL
            const string root = "/vfs_streamingassets";
#else
            var root = Application.streamingAssetsPath;
#endif
            var directory = ContentLoadManager.RegisterContentDirectory(root + "/" + DirectoryName);
            LengthyContent? content = null;
            try
            {
                var roots = ContentLoadManager.GetRootAssets<LengthyContent>(directory);
                if (roots.Length != 1)
                {
                    throw new InvalidOperationException("Expected one LengthyContent root in " + DirectoryName + ", found " + roots.Length + ".");
                }

                content = roots[0];
                var sheet = content.LoadDefaultStyleSheet();
                Application.quitting += Unregister;
                s_content = content;
                return sheet;
            }
            catch
            {
                ReleaseContent();
                throw;
            }

            void Unregister()
            {
                Application.quitting -= Unregister;
                s_content = null;
                ReleaseContent();
            }

            void ReleaseContent()
            {
                try
                {
                    content?._defaultStyleSheet?.Release();
                }
                finally
                {
                    ContentLoadManager.UnregisterContentDirectory(directory);
                }
            }
        }
    }
}