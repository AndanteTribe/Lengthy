#nullable enable

using System.Linq;
using Lengthy.Internal;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lengthy.Tests
{
    /// <summary>
    /// Tests for a directly constructed <see cref="LengthyView"/> added to an existing UIDocument.
    /// </summary>
    public class LengthyViewPanelTest : LengthyUITestFixture
    {
        [TearDown]
        public void TearDown()
        {
            // The fixture clears the children of the root after each test, but not its stylesheets.
            rootVisualElement.styleSheets.Clear();
        }

        [Test]
        public void DefaultStyleSheet_IsAddedWhenParentHasNoStyleSheets()
        {
            Assert.That(rootVisualElement.styleSheets.count, Is.Zero);

            rootVisualElement.Add(new LengthyView("text"));

            Assert.That(rootVisualElement.styleSheets.count, Is.EqualTo(1));
            Assert.That(rootVisualElement.styleSheets[0], Is.SameAs(LengthyContent.GetDefaultStyleSheet()));
        }

        [Test]
        public void DefaultStyleSheet_IsNotAddedWhenParentHasStyleSheets()
        {
            var custom = ScriptableObject.CreateInstance<StyleSheet>();
            try
            {
                rootVisualElement.styleSheets.Add(custom);

                rootVisualElement.Add(new LengthyView("text"));

                Assert.That(rootVisualElement.styleSheets.count, Is.EqualTo(1));
                Assert.That(rootVisualElement.styleSheets[0], Is.SameAs(custom));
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
                rootVisualElement.styleSheets.Add(custom);

                rootVisualElement.Add(new LengthyView("text", alwaysIncludeDefaultStyleSheet: true));

                Assert.That(rootVisualElement.styleSheets.count, Is.EqualTo(2));
                Assert.That(rootVisualElement.styleSheets[0], Is.SameAs(LengthyContent.GetDefaultStyleSheet()), "The default stylesheet must come first so custom styles can override it.");
                Assert.That(rootVisualElement.styleSheets[1], Is.SameAs(custom));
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

            rootVisualElement.Add(detachedParent);

            Assert.That(detachedParent.styleSheets.count, Is.EqualTo(1));
            Assert.That(detachedParent.styleSheets[0], Is.SameAs(LengthyContent.GetDefaultStyleSheet()));
        }

        [Test]
        public void DefaultStyleSheet_IsAddedOnlyOnFirstAttach()
        {
            var view = new LengthyView("text", alwaysIncludeDefaultStyleSheet: true);

            rootVisualElement.Add(view);
            view.RemoveFromHierarchy();
            rootVisualElement.Add(view);

            Assert.That(rootVisualElement.styleSheets.count, Is.EqualTo(1));
        }

        [Test]
        public void CloseButton_RemovesViewFromParent()
        {
            var view = new LengthyView("text", "Document");
            rootVisualElement.Add(view);

            ClickCloseButton(view);

            Assert.That(view.parent, Is.Null);
            Assert.That(rootVisualElement.Contains(view), Is.False);
        }

        [Test]
        public void CloseButton_WorksWithoutTitle()
        {
            var view = new LengthyView("text");
            rootVisualElement.Add(view);

            ClickCloseButton(view);

            Assert.That(view.parent, Is.Null);
        }

        [Test]
        public void CloseButton_WorksAgainAfterViewIsReAdded()
        {
            var view = new LengthyView("text");

            rootVisualElement.Add(view);
            ClickCloseButton(view);
            Assert.That(view.parent, Is.Null);

            rootVisualElement.Add(view);
            ClickCloseButton(view);
            Assert.That(view.parent, Is.Null);
        }

        [Test]
        public void RemoveFromHierarchy_RemovesViewProgrammatically()
        {
            var view = new LengthyView("text");
            rootVisualElement.Add(view);

            view.RemoveFromHierarchy();

            Assert.That(view.parent, Is.Null);
            Assert.That(view.panel, Is.Null);
        }

        [Test]
        public void Paragraphs_AreRendered()
        {
            var values = new[] { "First paragraph.", "Second paragraph.", "Third paragraph." };
            var view = new LengthyView(values, "Document");
            rootVisualElement.Add(view);

            simulate.FrameUpdate();

            Assert.That(LengthyTestUtility.GetParagraphTexts(view), Is.EquivalentTo(values));
        }

        [Test]
        public void Paragraphs_AreRenderedAgainAfterReAttach()
        {
            var values = new[] { "Alpha", "Beta" };
            var view = new LengthyView(values);
            var listView = view.Q<ListView>();
            rootVisualElement.Add(view);

            simulate.FrameUpdate();
            Assert.That(LengthyTestUtility.GetParagraphTexts(view), Is.EquivalentTo(values));

            view.RemoveFromHierarchy();
            Assert.That(listView.bindItem, Is.Null, "The bind callback is returned to the pool on detach.");

            rootVisualElement.Add(view);
            Assert.That(listView.bindItem, Is.Not.Null, "The bind callback is rented again on re-attach.");
            listView.Rebuild();

            simulate.FrameUpdate();
            Assert.That(LengthyTestUtility.GetParagraphTexts(view), Is.EqualTo(values));
        }

        [Test]
        public void LongDocument_IsVirtualized()
        {
            var values = Enumerable.Range(0, 10000).Select(static i => $"Paragraph {i}").ToArray();
            var view = new LengthyView(values);
            rootVisualElement.Add(view);

            simulate.FrameUpdate();

            var rendered = LengthyTestUtility.GetParagraphTexts(view);
            Assert.That(rendered.Count, Is.LessThan(values.Length), "Only visible paragraphs should be realized.");
            Assert.That(rendered, Does.Contain("Paragraph 0"));
        }

        [Test]
        public void MultipleViews_RenderIndependently()
        {
            var first = new LengthyView(new[] { "first-a", "first-b" });
            var second = new LengthyView(new[] { "second-a" });
            var firstHost = new VisualElement { style = { flexGrow = 1 } };
            var secondHost = new VisualElement { style = { flexGrow = 1 } };
            firstHost.Add(first);
            secondHost.Add(second);
            rootVisualElement.Add(firstHost);
            rootVisualElement.Add(secondHost);

            simulate.FrameUpdate();

            Assert.That(LengthyTestUtility.GetParagraphTexts(first), Is.EquivalentTo(new[] { "first-a", "first-b" }));
            Assert.That(LengthyTestUtility.GetParagraphTexts(second), Is.EquivalentTo(new[] { "second-a" }));
        }
    }
}
