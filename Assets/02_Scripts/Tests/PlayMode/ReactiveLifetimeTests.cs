using System.Collections;
using NUnit.Framework;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceAI.Tests
{
    public sealed class ReactiveLifetimeTests
    {
        [UnityTest]
        public IEnumerator DestroyingViewDisposesSubscriptionWithoutDisposingSessionValue()
        {
            using var value = new ReactiveProperty<int>(1);
            var view = new GameObject("Reactive view lifetime test");
            int observed = 0;
            int notifications = 0;
            try
            {
                value.Subscribe(next => { observed = next; notifications++; }).AddTo(view);
                value.Value = 2;
                Assert.That(observed, Is.EqualTo(2));
                Assert.That(notifications, Is.EqualTo(2));
                Object.Destroy(view);
                yield return null;
                value.Value = 3;
                Assert.That(value.Value, Is.EqualTo(3));
                Assert.That(observed, Is.EqualTo(2));
                Assert.That(notifications, Is.EqualTo(2));
            }
            finally { if (view != null) Object.DestroyImmediate(view); }
        }
    }
}
