using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using SlotGame.UI;

namespace SlotGame.Tests
{
    /// <summary>
    /// Regression tests for the banner lifecycle bug (hiding used to deactivate the very GameObject the coroutine runs on).
    /// These need the Unity Test Runner (EditMode); they cannot run outside the Editor.
    /// </summary>
    public sealed class WinCelebrationTests
    {
        private GameObject banner;
        private WinCelebration celebration;
        private CanvasGroup group;

        [SetUp]
        public void SetUp()
        {
            banner = new GameObject("Banner", typeof(RectTransform), typeof(CanvasGroup));
            group = banner.GetComponent<CanvasGroup>();
            celebration = banner.AddComponent<WinCelebration>();
            var so = new SerializedObject(celebration);
            so.FindProperty("bannerGroup").objectReferenceValue = group;
            so.FindProperty("bannerRect").objectReferenceValue = banner.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(banner);

        [Test] public void HideImmediate_KeepsBannerObjectActive_SoCoroutinesCanStart()
        {
            celebration.HideImmediate();
            Assert.IsTrue(banner.activeSelf, "Banner GameObject must stay active when hidden.");
            Assert.AreEqual(0f, group.alpha);
            Assert.IsFalse(group.blocksRaycasts);
        }

        [Test] public void HideImmediate_CanBeCalledRepeatedly()
        {
            celebration.HideImmediate(); celebration.HideImmediate();
            Assert.IsTrue(banner.activeSelf);
            Assert.IsFalse(celebration.IsShowing);
        }
    }
}
