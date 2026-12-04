#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lengthy.Tests
{
    /// <summary>
    /// Helpers shared by the Lengthy test fixtures.
    /// </summary>
    internal static class LengthyTestUtility
    {
        public const int DefaultFrameTimeout = 120;

        /// <summary>
        /// Sends a click event to the given element, the same way a pointer click would reach its callbacks.
        /// </summary>
        public static void Click(VisualElement element)
        {
            Assert.That(element.panel, Is.Not.Null, "The element must be attached to a panel to receive events.");
            using var evt = ClickEvent.GetPooled();
            evt.target = element;
            element.SendEvent(evt);
        }

        /// <summary>
        /// Yields frames until the condition is met, failing the test after the timeout.
        /// </summary>
        public static IEnumerator WaitUntil(Func<bool> condition, string message, int frameTimeout = DefaultFrameTimeout)
        {
            for (var i = 0; i < frameTimeout; i++)
            {
                if (condition())
                {
                    yield break;
                }
                yield return null;
            }
            Assert.That(condition(), Is.True, message);
        }

        /// <summary>
        /// Returns the texts of the paragraph labels currently realized by the list view.
        /// </summary>
        public static List<string> GetParagraphTexts(VisualElement root)
            => root.Query<Label>(className: "lengthy-paragraph").ToList().Select(static label => label.text).ToList();

        /// <summary>
        /// Returns every UIDocument created by <see cref="LengthyView.ShowAsync(string[], string, System.Threading.CancellationToken)"/>.
        /// </summary>
        public static UIDocument[] FindShownDocuments()
            => UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(static document => document.name == nameof(LengthyView))
                .ToArray();

        /// <summary>
        /// Destroys every GameObject left over by ShowAsync so that tests stay independent.
        /// </summary>
        public static void DestroyShownDocuments()
        {
            foreach (var document in FindShownDocuments())
            {
                UnityEngine.Object.Destroy(document.gameObject);
            }
        }
    }

    /// <summary>
    /// A runtime UIDocument with a fixed-size container, used to host directly constructed views.
    /// </summary>
    internal sealed class TestPanel : IDisposable
    {
        private readonly GameObject _gameObject;
        private readonly PanelSettings _panelSettings;
        private readonly ThemeStyleSheet _themeStyleSheet;

        public VisualElement Root { get; }

        public TestPanel()
        {
            _themeStyleSheet = ScriptableObject.CreateInstance<ThemeStyleSheet>();
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _panelSettings.themeStyleSheet = _themeStyleSheet;
            _gameObject = new GameObject("LengthyTestPanel");
            var document = _gameObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;

            // A fixed size keeps the ListView layout independent of the screen size of the test runner.
            Root = new VisualElement { name = "test-container" };
            Root.style.width = 800;
            Root.style.height = 600;
            document.rootVisualElement.Add(Root);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_gameObject);
            UnityEngine.Object.Destroy(_panelSettings);
            UnityEngine.Object.Destroy(_themeStyleSheet);
        }
    }
}
