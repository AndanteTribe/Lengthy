#nullable enable

using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lengthy.Tests
{
    /// <summary>
    /// Tests for the visual tree built by the public <see cref="LengthyView"/> constructors.
    /// These tests do not need a panel.
    /// </summary>
    public class LengthyViewConstructorTest
    {
        [Test]
        public void Root_HasRootClassAndWindow()
        {
            var view = new LengthyView("text");

            Assert.That(view.ClassListContains("lengthy-root"), Is.True);
            Assert.That(view.childCount, Is.EqualTo(1));
            Assert.That(view[0].ClassListContains("lengthy-window"), Is.True);
        }

        [Test]
        public void Window_ContainsTopBarAndList()
        {
            var view = new LengthyView("text", "Title");
            var window = view.Q(className: "lengthy-window");

            Assert.That(window, Is.Not.Null);
            Assert.That(window.childCount, Is.EqualTo(2));
            Assert.That(window[0].ClassListContains("lengthy-top-bar--with-title"), Is.True);
            Assert.That(window[1], Is.InstanceOf<ListView>());
            Assert.That(window[1].ClassListContains("lengthy-list"), Is.True);
        }

        [Test]
        public void Title_WhenSpecified_ShowsTitleLabel()
        {
            var view = new LengthyView("text", "Document");

            var title = view.Q<Label>(className: "lengthy-title");
            Assert.That(title, Is.Not.Null);
            Assert.That(title.text, Is.EqualTo("Document"));
            Assert.That(view.Q(className: "lengthy-top-bar--with-title"), Is.Not.Null);
            Assert.That(view.Q(className: "lengthy-top-bar"), Is.Null);
        }

        [TestCase("")]
        [TestCase(null)]
        public void Title_WhenEmpty_HidesTitleLabel(string? title)
        {
            var view = new LengthyView("text", title!);

            Assert.That(view.Q<Label>(className: "lengthy-title"), Is.Null);
            Assert.That(view.Q(className: "lengthy-top-bar"), Is.Not.Null);
            Assert.That(view.Q(className: "lengthy-top-bar--with-title"), Is.Null);
        }

        [TestCase("")]
        [TestCase("Document")]
        public void CloseButton_IsAlwaysPresent(string title)
        {
            var view = new LengthyView("text", title);

            var closeButton = view.Q<Button>(className: "lengthy-close-button");
            Assert.That(closeButton, Is.Not.Null);
            Assert.That(closeButton.text, Is.EqualTo("X"));
        }

        [Test]
        public void StringConstructor_DisplaysSingleItem()
        {
            var view = new LengthyView("Line 1\nLine 2\nLine 3");

            var listView = view.Q<ListView>();
            Assert.That(listView.itemsSource, Is.EqualTo(new[] { "Line 1\nLine 2\nLine 3" }),
                "Line breaks must not be split into separate items.");
        }

        [Test]
        public void StringArrayConstructor_DisplaysEachElementAsItem()
        {
            var values = new[] { "First paragraph.", "Second paragraph.", "Third paragraph." };
            var view = new LengthyView(values);

            var listView = view.Q<ListView>();
            Assert.That(listView.itemsSource, Is.SameAs(values));
            Assert.That(listView.itemsSource.Count, Is.EqualTo(3));
        }

        [Test]
        public void StringArrayConstructor_AcceptsEmptyArray()
        {
            var view = new LengthyView(new string[0]);

            Assert.That(view.Q<ListView>().itemsSource.Count, Is.Zero);
        }

        [Test]
        public void TextAssetConstructor_DisplaysTextAsSingleItem()
        {
            var textAsset = new TextAsset("Asset line 1\nAsset line 2");
            try
            {
                var view = new LengthyView(textAsset, "From asset");

                Assert.That(view.Q<ListView>().itemsSource, Is.EqualTo(new[] { "Asset line 1\nAsset line 2" }));
                Assert.That(view.Q<Label>(className: "lengthy-title").text, Is.EqualTo("From asset"));
            }
            finally
            {
                Object.DestroyImmediate(textAsset);
            }
        }

        [Test]
        public void ListView_IsConfiguredForLongText()
        {
            var view = new LengthyView(new[] { "a", "b" });
            var listView = view.Q<ListView>();

            Assert.That(listView.virtualizationMethod, Is.EqualTo(CollectionVirtualizationMethod.DynamicHeight));
            Assert.That(listView.selectionType, Is.EqualTo(SelectionType.None));
            Assert.That(listView.makeItem, Is.Not.Null);
            Assert.That(listView.bindItem, Is.Not.Null);
        }

        [Test]
        public void MakeItem_CreatesParagraphLabel()
        {
            var listView = new LengthyView("text").Q<ListView>();

            var item = listView.makeItem();
            Assert.That(item, Is.InstanceOf<Label>());
            Assert.That(item.ClassListContains("lengthy-paragraph"), Is.True);
        }

        [Test]
        public void BindItem_SetsTextOfIndex()
        {
            var listView = new LengthyView(new[] { "zero", "one", "two" }).Q<ListView>();

            var label = (Label)listView.makeItem();
            listView.bindItem(label, 2);
            Assert.That(label.text, Is.EqualTo("two"));
            listView.bindItem(label, 0);
            Assert.That(label.text, Is.EqualTo("zero"));
        }

        [Test]
        public void MultipleViews_KeepTheirOwnItems()
        {
            var first = new LengthyView(new[] { "first" }).Q<ListView>();
            var second = new LengthyView(new[] { "second" }).Q<ListView>();

            var label = (Label)first.makeItem();
            first.bindItem(label, 0);
            Assert.That(label.text, Is.EqualTo("first"));
            second.bindItem(label, 0);
            Assert.That(label.text, Is.EqualTo("second"));
        }
    }
}
