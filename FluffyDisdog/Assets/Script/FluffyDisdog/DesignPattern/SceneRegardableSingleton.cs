using System;
using Script.FluffyDisdog.Managers;
using UnityEngine;

namespace FluffyDisdog
{
    public class SceneRegardableSingleton<T>:MonoBehaviour
    {
        private static T Instance;
        public static T GetInstance() => Instance;

        public static T I => GetInstance();

        public static bool ExistInstance() => Instance != null;

        protected virtual void Awake()
        {
            Instance = GetComponent<T>();
        }

        // 자식 클래스가 Start를 정의하면 Unity는 자식 것만 호출하므로, virtual로 두고 자식에서 base.Start()를 호출한다. (DEV-17 b)
        protected virtual void Start()
        {
            LoadSceneManager.I.BindSceneAction(OnSceneEnd);
        }

        private void OnSceneEnd()
          => Instance = default(T);
    }
}