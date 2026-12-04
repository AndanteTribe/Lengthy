#nullable enable

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Lengthy.Tests
{
    /// <summary>
    /// Tests for a directly constructed <see cref="LengthyView"/> added to an existing UIDocument.
    /// </summary>
    public class LengthyViewPanelTest
    {
        private TestPanel _panel = null!;
        private StyleSheet _defaultStyleSheet = null!;

        [SetUp]
        public void SetUp()
        {
            _panel = new TestPanel();
            _defaultStyleSheet = Resources.Load<StyleSheet>("DefaultLengthyUss");
            Assert.That(_defaultStyleSheet, Is.Not.Null, "The default stylesheet must be loadable from Resources.");
        }

        [TearDown]
        public void TearDown()
        {
            _panel.Dispose();
        }

        [Test]
        public void DefaultStyleSheet_IsAddedWhenParentHasNoStyleSheets()
        {
            Assert.That(_panel.Root.styleSheets.count, Is.Zero);

            _panel.Root.Add(new LengthyView("text"));

            Assert.That(_panel.Root.styleSheets.count, Is.EqualTo(1));
            Assert.That(_panel.Root.styleSheets[0], Is.SameAs(_defaultStyleSheet));
        }

        [Test]
        public void DefaultStyleSheet_IsNotAddedWhenParentHasStyleSheets()
        {
            var custom = ScriptableObject.CreateInstance<StyleSheet>();
            try
            {
                _panel.Root.styleSheets.Add(custom);

                _panel.Root.Add(new LengthyView("text"));

                Assert.That(_panel.Root.styleSheets.count, Is.EqualTo(1));
                Assert.That(_panel.Root.styleSheets[0], Is.SameAs(custom));
            }
            finally
            {
                Object.Destroy(custom);
            }
        }

        [Test]
        public void DefaultStyleSheet_IsInsertedFirstWhenAlwaysIncludeIsTrue()
        {
            var custom = ScriptableObject.CreateInstance<StyleSheet>();
            try
            {
                _panel.Root.styleSheets.Add(custom);

                _panel.Root.Add(new LengthyView("text", alwaysIncludeDefaultStyleSheet: true));

                Assert.That(_panel.Root.styleSheets.count, Is.EqualTo(2));
                Assert.That(_panel.Root.styleSheets[0], Is.SameAs(_defaultStyleSheet), "The default stylesheet must come first so custom styles can override it.");
                Assert.That(_panel.Root.styleSheets[1], Is.SameAs(custom));
            }
            finally
            {
                Object.Destroy(custom);
            }
        }

        [Test]
        public void DefaultStyleSheet_IsNotAddedBeforeAttachingToPanel()
        {
            var detachedParent = new VisualElement();

            detachedParent.Add(new LengthyView("text"));

            Assert.That(detachedParent.styleSheets.count, Is.Zero);

            _panel.Root.Add(detachedParent);

            Assert.That(detachedParent.styleSheets.count, Is.EqualTo(1));
            Assert.That(detachedParent.styleSheets[0], Is.SameAs(_defaultStyleSheet));
        }

        [Test]
        public void DefaultStyleSheet_IsAddedOnlyOnFirstAttach()
        {
            var view = new LengthyView("text", alwaysIncludeDefaultStyleSheet: true);

            _panel.Root.Add(view);
            view.RemoveFromHierarchy();
            _panel.Root.Add(view);

            Assert.That(_panel.Root.styleSheets.count, Is.EqualTo(1));
        }

        [Test]
        public void CloseButton_RemovesViewFromParent()
        {
            var view = new LengthyView("text", "Document");
            _panel.Root.Add(view);

            LengthyTestUtility.Click(view.Q<Button>(className: "lengthy-close-button"));

            Assert.That(view.parent, Is.Null);
            Assert.That(_panel.Root.Contains(view), Is.False);
        }

        [Test]
        public void CloseButton_WorksWithoutTitle()
        {
            var view = new LengthyView("text");
            _panel.Root.Add(view);

            LengthyTestUtility.Click(view.Q<Button>(className: "lengthy-close-button"));

            Assert.That(view.parent, Is.Null);
        }

        [Test]
        public void CloseButton_WorksAgainAfterViewIsReAdded()
        {
            var view = new LengthyView("text");
            var closeButton = view.Q<Button>(className: "lengthy-close-button");

            _panel.Root.Add(view);
            LengthyTestUtility.Click(closeButton);
            Assert.That(view.parent, Is.Null);

            _panel.Root.Add(view);
            LengthyTestUtility.Click(closeButton);
            Assert.That(view.parent, Is.Null);
        }

        [Test]
        public void RemoveFromHierarchy_RemovesViewProgrammatically()
        {
            var view = new LengthyView("text");
            _panel.Root.Add(view);

            view.RemoveFromHierarchy();

            Assert.That(view.parent, Is.Null);
            Assert.That(view.panel, Is.Null);
        }

        [UnityTest]
        public IEnumerator Paragraphs_AreRendered()
        {
            var values = new[] { "First paragraph.", "Second paragraph.", "Third paragraph." };
            var view = new LengthyView(values, "Document");
            _panel.Root.Add(view);

            yield return LengthyTestUtility.WaitUntil(
                () => LengthyTestUtility.GetParagraphTexts(view).Count == values.Length,
                "All paragraphs should be realized by the list view.");

            Assert.That(LengthyTestUtility.GetParagraphTexts(view), Is.EquivalentTo(values));
        }

        [UnityTest]
        public IEnumerator Paragraphs_AreRenderedAgainAfterReAttach()
        {
            var values = new[] { "Alpha", "Beta" };
            var view = new LengthyView(values);
            var listView = view.Q<ListView>();
            _panel.Root.Add(view);

            yield return LengthyTestUtility.WaitUntil(
                () => LengthyTestUtility.GetParagraphTexts(view).Count == values.Length,
                "Paragraphs should be rendered on the first attach.");

            view.RemoveFromHierarchy();
            Assert.That(listView.bindItem, Is.Null, "The bind callback is returned to the pool on detach.");

            _panel.Root.Add(view);
            Assert.That(listView.bindItem, Is.Not.Null, "The bind callback is rented again on re-attach.");
            listView.Rebuild();

            yield return LengthyTestUtility.WaitUntil(
                () => LengthyTestUtility.GetParagraphTexts(view).SequenceEqual(values),
                "Paragraphs should be rendered again after re-attaching.");
        }

        [UnityTest]
        public IEnumerator LongDocument_IsVirtualized()
        {
            var values = Enumerable.Range(0, 10000).Select(static i => $"Paragraph {i}").ToArray();
            var view = new LengthyView(values);
            _panel.Root.Add(view);

            yield return LengthyTestUtility.WaitUntil(
                () => LengthyTestUtility.GetParagraphTexts(view).Count > 0,
                "Some paragraphs should be rendered.");

            var rendered = LengthyTestUtility.GetParagraphTexts(view);
            Assert.That(rendered.Count, Is.LessThan(values.Length), "Only visible paragraphs should be realized.");
            Assert.That(rendered, Does.Contain("Paragraph 0"));
        }

        [UnityTest]
        public IEnumerator MultipleViews_RenderIndependently()
        {
            var first = new LengthyView(new[] { "first-a", "first-b" });
            var second = new LengthyView(new[] { "second-a" });
            var firstHost = new VisualElement { style = { flexGrow = 1 } };
            var secondHost = new VisualElement { style = { flexGrow = 1 } };
            firstHost.Add(first);
            secondHost.Add(second);
            _panel.Root.Add(firstHost);
            _panel.Root.Add(secondHost);

            yield return LengthyTestUtility.WaitUntil(
                () => LengthyTestUtility.GetParagraphTexts(first).Count == 2 && LengthyTestUtility.GetParagraphTexts(second).Count == 1,
                "Both views should render their own paragraphs.");

            Assert.That(LengthyTestUtility.GetParagraphTexts(first), Is.EquivalentTo(new[] { "first-a", "first-b" }));
            Assert.That(LengthyTestUtility.GetParagraphTexts(second), Is.EquivalentTo(new[] { "second-a" }));
        }
    }
}
