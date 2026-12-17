using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Ravars.Core.UI;

namespace Ravars.Core.Tests.Runtime
{
    public class UIManagerTests
    {
        [UIWindow("UI/NonExistentCachedTestView", UILayer.Overlays, false)]
        private class CachedTestView : UIView
        {
            public int InitializeCount { get; private set; }
            public int ShowCount { get; private set; }
            public int HideCount { get; private set; }

            public override void Initialize()
            {
                base.Initialize();
                InitializeCount++;
            }

            public override void Show()
            {
                base.Show();
                ShowCount++;
            }

            public override void Hide()
            {
                base.Hide();
                HideCount++;
            }
        }

        private GameObject _uiManagerGo;
        private UIManager _uiManager;

        [SetUp]
        public void SetUp()
        {
            _uiManagerGo = new GameObject("TestUIManager");
            _uiManager = _uiManagerGo.AddComponent<UIManager>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_uiManager != null)
            {
                _uiManager.CloseAll();
            }
            if (_uiManagerGo != null)
            {
                Object.Destroy(_uiManagerGo);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpenCloseReopen_DestroyOnCloseFalse_ReusesCachedInstance()
        {
            yield return null;

            LogAssert.Expect(LogType.Warning, "Prefab not found at UI/NonExistentCachedTestView for CachedTestView. Attempting dynamic fallback construction.");
            var first = _uiManager.Open<CachedTestView>();
            Assert.IsNotNull(first);
            Assert.AreEqual(1, first.InitializeCount);
            Assert.AreEqual(1, first.ShowCount);
            Assert.IsTrue(_uiManager.IsOpen<CachedTestView>());

            _uiManager.Close<CachedTestView>();
            Assert.IsFalse(_uiManager.IsOpen<CachedTestView>());
            Assert.AreEqual(1, first.HideCount);
            Assert.IsFalse(first.gameObject.activeSelf);

            var second = _uiManager.Open<CachedTestView>();
            Assert.AreSame(first, second, "Re-opening a DestroyOnClose=false view should reuse the cached instance.");
            Assert.AreEqual(1, second.InitializeCount, "Cached view should not be re-initialized.");
            Assert.AreEqual(2, second.ShowCount);
            Assert.IsTrue(second.gameObject.activeSelf);
            Assert.AreEqual(1, _uiManager.transform.childCount, "No duplicate view GameObjects should be instantiated.");
        }

        [UnityTest]
        public IEnumerator CloseAll_DestroysCachedViews()
        {
            yield return null;

            LogAssert.Expect(LogType.Warning, "Prefab not found at UI/NonExistentCachedTestView for CachedTestView. Attempting dynamic fallback construction.");
            var view = _uiManager.Open<CachedTestView>();
            _uiManager.Close<CachedTestView>();

            _uiManager.CloseAll();
            yield return null;

            Assert.IsTrue(view == null, "CloseAll should destroy cached views as well as active views.");
        }
    }
}
