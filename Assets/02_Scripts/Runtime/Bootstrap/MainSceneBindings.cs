using System;
using DefenceAI.Application;
using UnityEngine;

namespace DefenceAI.Bootstrap
{
    // Scene-owned references will be wired here. Persistent state remains on the entry root.
    public sealed class MainSceneBindings : MonoBehaviour
    {
        public UserDataManager Session { get; private set; }
        public bool IsInitialized => Session != null;

        public void Initialize(UserDataManager session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (Session != null && !ReferenceEquals(Session, session))
                throw new InvalidOperationException("Detach scene consumers before switching accounts.");
            Session = session;
        }

        private void OnDestroy() => Session = null;
    }
}
