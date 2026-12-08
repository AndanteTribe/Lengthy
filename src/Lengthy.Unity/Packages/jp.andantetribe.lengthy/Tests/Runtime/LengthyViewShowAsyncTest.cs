#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Lengthy.Internal;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Lengthy.Tests
{
    /// <summary>
    /// Tests for <see cref="LengthyView.ShowAsync(string[], string, CancellationToken)"/> and its overloads.
    /// </summary>
    public class LengthyViewShowAsyncTest
    {
        private readonly List<CancellationTokenSource> _cancellationTokenSources = new();

        private CancellationTokenSource CreateCancellationTokenSource()
        {
            var cts = new CancellationTokenSource();
            _cancellationTokenSources.Add(cts);
            return cts;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LengthyTestUtility.DestroyShownDocuments();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Canceling closes any view a test left open and returns its source to the pool.
            foreach (var cts in _cancellationTokenSources)
            {
                cts.Cancel();
                cts.Dispose();
            }
            _cancellationTokenSources.Clear();
            yield return null;
            LengthyTestUtility.DestroyShownDocuments();
            yield return null;
        }

        #region Argument validation

        [Test]
        public void ShowAsync_NullTextAsset_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => LengthyView.ShowAsync((TextAsset)null!));
        }

        [Test]
        public void ShowAsync_NullString_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => LengthyView.ShowAsync((string)null!));
        }

        [Test]
        public void ShowAsync_NullStringArray_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => LengthyView.ShowAsync((string[])null!));
        }

        [Test]
        public void ShowAsync_AlreadyCanceledToken_ReturnsCanceledTaskWithoutCreatingView()
        {
            var cts = CreateCancellationTokenSource();
            cts.Cancel();
            var token = cts.Token;
            var textAsset = new TextAsset("text");

            try
            {
                AssertCanceled(LengthyView.ShowAsync(textAsset, "Title", token), token);
                AssertCanceled(LengthyView.ShowAsync("text", "Title", token), token);
                AssertCanceled(LengthyView.ShowAsync(new[] { "text" }, "Title", token), token);
                Assert.That(LengthyTestUtility.FindShownDocuments(), Is.Empty);
            }
            finally
            {
                UnityEngine.Object.Destroy(textAsset);
            }

            static void AssertCanceled(ValueTask task, CancellationToken expectedToken)
            {
                Assert.That(task.IsCanceled, Is.True);
                var exception = Assert.Catch<OperationCanceledException>(() => task.GetAwaiter().GetResult());
                Assert.That(exception!.CancellationToken, Is.EqualTo(expectedToken));
            }
        }

        #endregion

        #region Display

        [Test]
        public void ShowAsync_CreatesDocumentWithView()
        {
            var cts = CreateCancellationTokenSource();
            _ = Capture(LengthyView.ShowAsync("text", "Document", cts.Token));

            var documents = LengthyTestUtility.FindShownDocuments();
            Assert.That(documents.Length, Is.EqualTo(1));

            var document = documents[0];
            Assert.That(document.panelSettings, Is.Not.Null);
            Assert.That(document.panelSettings.themeStyleSheet, Is.Not.Null);

            var view = document.rootVisualElement.Q<LengthyView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Q<Label>(className: "lengthy-title").text, Is.EqualTo("Document"));
        }

        [Test]
        public void ShowAsync_EmptyTitle_HidesTitleLabel()
        {
            var cts = CreateCancellationTokenSource();
            _ = Capture(LengthyView.ShowAsync("text", "", cts.Token));

            var view = GetSingleShownView();
            Assert.That(view.Q<Label>(className: "lengthy-title"), Is.Null);
            Assert.That(view.Q<Button>(className: "lengthy-close-button"), Is.Not.Null);
        }

        [Test]
        public void ShowAsync_AppliesDefaultStyleSheet()
        {
            var cts = CreateCancellationTokenSource();
            _ = Capture(LengthyView.ShowAsync("text", "Document", cts.Token));

            var document = LengthyTestUtility.FindShownDocuments().Single();
            var defaultStyleSheet = LengthyContent.GetDefaultStyleSheet();
            Assert.That(document.rootVisualElement.styleSheets.Contains(defaultStyleSheet), Is.True);
        }

        [Test]
        public void ShowAsync_PersistsAcrossSceneChanges()
        {
            var cts = CreateCancellationTokenSource();
            _ = Capture(LengthyView.ShowAsync("text", "Document", cts.Token));

            var document = LengthyTestUtility.FindShownDocuments().Single();
            Assert.That(document.gameObject.scene.name, Is.EqualTo("DontDestroyOnLoad"));
        }

        [Test]
        public void ShowAsync_String_DisplaysSingleItem()
        {
            var cts = CreateCancellationTokenSource();
            _ = Capture(LengthyView.ShowAsync("Line 1\nLine 2", "Document", cts.Token));

            Assert.That(GetSingleShownView().Q<ListView>().itemsSource, Is.EqualTo(new[] { "Line 1\nLine 2" }));
        }

        [Test]
        public void ShowAsync_StringArray_DisplaysEachElementAsItem()
        {
            var values = new[] { "First.", "Second.", "Third." };
            var cts = CreateCancellationTokenSource();
            _ = Capture(LengthyView.ShowAsync(values, "Document", cts.Token));

            Assert.That(GetSingleShownView().Q<ListView>().itemsSource, Is.EqualTo(values));
        }

        [Test]
        public void ShowAsync_TextAsset_DisplaysTextAsSingleItem()
        {
            var textAsset = new TextAsset("Asset text\nwith lines");
            try
            {
                var cts = CreateCancellationTokenSource();
                _ = Capture(LengthyView.ShowAsync(textAsset, "Document", cts.Token));

                Assert.That(GetSingleShownView().Q<ListView>().itemsSource, Is.EqualTo(new[] { "Asset text\nwith lines" }));
            }
            finally
            {
                UnityEngine.Object.Destroy(textAsset);
            }
        }

        [UnityTest]
        public IEnumerator ShowAsync_RendersParagraphs()
        {
            var values = new[] { "First paragraph.", "Second paragraph." };
            var cts = CreateCancellationTokenSource();
            _ = Capture(LengthyView.ShowAsync(values, "Document", cts.Token));
            var view = GetSingleShownView();

            yield return LengthyTestUtility.WaitUntil(
                () => LengthyTestUtility.GetParagraphTexts(view).Count == values.Length,
                "All paragraphs should be rendered.");

            Assert.That(LengthyTestUtility.GetParagraphTexts(view), Is.EquivalentTo(values));
        }

        #endregion

        #region Completion

        [UnityTest]
        public IEnumerator CloseButton_CompletesSuccessfully()
        {
            var task = Capture(LengthyView.ShowAsync("text", "Document"));
            var document = LengthyTestUtility.FindShownDocuments().Single();
            yield return null;

            Assert.That(task.IsCompleted, Is.False, "The operation must stay pending until the view is closed.");

            LengthyTestUtility.Click(document.rootVisualElement.Q<Button>(className: "lengthy-close-button"));

            yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, "The operation should complete after closing.");
            Assert.That(task.Result, Is.Null, "Closing must complete without an exception.");
        }

        [UnityTest]
        public IEnumerator CloseButton_DestroysGeneratedObjects()
        {
            var task = Capture(LengthyView.ShowAsync("text", "Document"));
            var document = LengthyTestUtility.FindShownDocuments().Single();
            var gameObject = document.gameObject;
            var panelSettings = document.panelSettings;
            var themeStyleSheet = panelSettings.themeStyleSheet;

            LengthyTestUtility.Click(document.rootVisualElement.Q<Button>(className: "lengthy-close-button"));
            yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, "The operation should complete after closing.");
            yield return null;

            Assert.That(gameObject == null, Is.True, "The generated GameObject must be destroyed.");
            Assert.That(panelSettings == null, Is.True, "The generated PanelSettings must be destroyed.");
            Assert.That(themeStyleSheet == null, Is.True, "The generated ThemeStyleSheet must be destroyed.");
        }

        [UnityTest]
        public IEnumerator CloseButton_ClickedTwice_CompletesOnce()
        {
            var task = Capture(LengthyView.ShowAsync("text", "Document"));
            var closeButton = LengthyTestUtility.FindShownDocuments().Single().rootVisualElement.Q<Button>(className: "lengthy-close-button");

            LengthyTestUtility.Click(closeButton);
            if (closeButton.panel != null)
            {
                LengthyTestUtility.Click(closeButton);
            }

            yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, "The operation should complete after closing.");
            Assert.That(task.Result, Is.Null);
        }

        #endregion

        #region Cancellation

        [UnityTest]
        public IEnumerator Cancel_ThrowsOperationCanceledExceptionWithToken()
        {
            var cts = CreateCancellationTokenSource();
            var task = Capture(LengthyView.ShowAsync("text", "Document", cts.Token));
            yield return null;

            cts.Cancel();

            yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, "The operation should complete after cancellation.");
            Assert.That(task.Result, Is.InstanceOf<OperationCanceledException>());
            Assert.That(((OperationCanceledException)task.Result!).CancellationToken, Is.EqualTo(cts.Token));
        }

        [UnityTest]
        public IEnumerator Cancel_DestroysGeneratedObjects()
        {
            var cts = CreateCancellationTokenSource();
            var task = Capture(LengthyView.ShowAsync("text", "Document", cts.Token));
            var document = LengthyTestUtility.FindShownDocuments().Single();
            var gameObject = document.gameObject;
            var panelSettings = document.panelSettings;
            var themeStyleSheet = panelSettings.themeStyleSheet;

            cts.Cancel();
            yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, "The operation should complete after cancellation.");
            yield return null;

            Assert.That(gameObject == null, Is.True, "The generated GameObject must be destroyed.");
            Assert.That(panelSettings == null, Is.True, "The generated PanelSettings must be destroyed.");
            Assert.That(themeStyleSheet == null, Is.True, "The generated ThemeStyleSheet must be destroyed.");
        }

        [UnityTest]
        public IEnumerator Cancel_AfterClose_HasNoEffect()
        {
            var cts = CreateCancellationTokenSource();
            var task = Capture(LengthyView.ShowAsync("text", "Document", cts.Token));

            LengthyTestUtility.Click(LengthyTestUtility.FindShownDocuments().Single().rootVisualElement.Q<Button>(className: "lengthy-close-button"));
            yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, "The operation should complete after closing.");

            Assert.DoesNotThrow(() => cts.Cancel());
            yield return null;
            Assert.That(task.Result, Is.Null);
        }

        [UnityTest]
        public IEnumerator Cancel_AfterClose_DoesNotAffectNextOperation()
        {
            var firstCts = CreateCancellationTokenSource();
            var first = Capture(LengthyView.ShowAsync("first", "First", firstCts.Token));
            LengthyTestUtility.Click(GetSingleShownView().Q<Button>(className: "lengthy-close-button"));
            yield return LengthyTestUtility.WaitUntil(() => first.IsCompleted, "The first operation should complete.");
            yield return null;

            // The pooled source is reused here; canceling the old token must not close the new view.
            var second = Capture(LengthyView.ShowAsync("second", "Second"));
            firstCts.Cancel();
            yield return null;

            Assert.That(second.IsCompleted, Is.False);
            Assert.That(LengthyTestUtility.FindShownDocuments().Length, Is.EqualTo(1));

            LengthyTestUtility.Click(GetSingleShownView().Q<Button>(className: "lengthy-close-button"));
            yield return LengthyTestUtility.WaitUntil(() => second.IsCompleted, "The second operation should complete.");
            Assert.That(second.Result, Is.Null);
        }

        [UnityTest]
        public IEnumerator DestroyCancellationToken_ClosesViewWhenOwnerIsDestroyed()
        {
            var owner = new GameObject("LengthyOwner").AddComponent<OwnerBehaviour>();
            var task = Capture(LengthyView.ShowAsync("text", "Document", owner.destroyCancellationToken));
            var gameObject = LengthyTestUtility.FindShownDocuments().Single().gameObject;

            UnityEngine.Object.Destroy(owner.gameObject);

            yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, "Destroying the owner should cancel the operation.");
            yield return null;
            Assert.That(task.Result, Is.InstanceOf<OperationCanceledException>());
            Assert.That(gameObject == null, Is.True);
        }

        #endregion

        #region Multiple operations

        [UnityTest]
        public IEnumerator ShowAsync_Sequential_ReusesSourcesCorrectly()
        {
            for (var i = 0; i < 3; i++)
            {
                var task = Capture(LengthyView.ShowAsync($"text {i}", $"Document {i}"));
                var view = GetSingleShownView();
                Assert.That(view.Q<Label>(className: "lengthy-title").text, Is.EqualTo($"Document {i}"));

                LengthyTestUtility.Click(view.Q<Button>(className: "lengthy-close-button"));
                yield return LengthyTestUtility.WaitUntil(() => task.IsCompleted, $"Operation {i} should complete.");
                Assert.That(task.Result, Is.Null);
                yield return null;
            }

            Assert.That(LengthyTestUtility.FindShownDocuments(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ShowAsync_Concurrent_CompleteIndependently()
        {
            var secondCts = CreateCancellationTokenSource();
            var first = Capture(LengthyView.ShowAsync("first", "First"));
            var second = Capture(LengthyView.ShowAsync("second", "Second", secondCts.Token));

            var documents = LengthyTestUtility.FindShownDocuments();
            Assert.That(documents.Length, Is.EqualTo(2));
            var firstDocument = documents.Single(static d => d.rootVisualElement.Q<Label>(className: "lengthy-title").text == "First");

            secondCts.Cancel();
            yield return LengthyTestUtility.WaitUntil(() => second.IsCompleted, "The second operation should be canceled.");
            yield return null;

            Assert.That(second.Result, Is.InstanceOf<OperationCanceledException>());
            Assert.That(first.IsCompleted, Is.False, "Canceling one operation must not close the other.");
            Assert.That(LengthyTestUtility.FindShownDocuments().Length, Is.EqualTo(1));

            LengthyTestUtility.Click(firstDocument.rootVisualElement.Q<Button>(className: "lengthy-close-button"));
            yield return LengthyTestUtility.WaitUntil(() => first.IsCompleted, "The first operation should complete.");
            Assert.That(first.Result, Is.Null);
        }

        #endregion

        private static LengthyView GetSingleShownView()
            => LengthyTestUtility.FindShownDocuments().Single().rootVisualElement.Q<LengthyView>();

        /// <summary>
        /// Awaits the operation exactly once and captures its exception, or null when it completed successfully.
        /// </summary>
        private static async Task<Exception?> Capture(ValueTask operation)
        {
            try
            {
                await operation;
                return null;
            }
            catch (Exception e)
            {
                return e;
            }
        }

        private sealed class OwnerBehaviour : MonoBehaviour
        {
        }
    }
}