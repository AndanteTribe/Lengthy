#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace Lengthy.Tests
{
    /// <summary>
    /// Helpers shared by the Lengthy test fixtures.
    /// </summary>
    internal static class LengthyTestUtility
    {
        public const int DefaultFrameTimeout = 120;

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
    /// A play mode fixture whose panel uses an empty theme and a fixed size.
    /// </summary>
    public abstract class LengthyUITestFixture : RuntimeUITestFixture
    {
        private ThemeStyleSheet _emptyTheme = null!;

        public override void FixtureOneTimeSetUp()
        {
            // The framework otherwise uses any theme loaded in the project, and throws when there is none.
            _emptyTheme = ScriptableObject.CreateInstance<ThemeStyleSheet>();
            themeStyleSheet = _emptyTheme;

            // A fixed size keeps the ListView layout independent of the screen size of the test runner.
            // It must fit in the 640x480 screen of batch mode, because clicks outside the screen are not delivered.
            panelSize = new Vector2(600, 450);
            base.FixtureOneTimeSetUp();
        }

        public override void FixtureOneTimeTearDown()
        {
            base.FixtureOneTimeTearDown();
            UnityEngine.Object.DestroyImmediate(_emptyTheme);
        }

        /// <summary>
        /// Lays out the view and clicks its close button at its actual position.
        /// </summary>
        protected void ClickCloseButton(LengthyView view)
        {
            simulate.FrameUpdate();
            simulate.Click(view.Q<Button>(className: "lengthy-close-button"));
        }
    }
}
