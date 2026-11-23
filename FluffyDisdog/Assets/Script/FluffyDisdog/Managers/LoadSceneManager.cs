using System;
using Cysharp.Threading.Tasks;
using FluffyDisdog;
using FluffyDisdog.Manager;
using FluffyDisdog.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace Script.FluffyDisdog.Managers
{
    public class LoadSceneManager:CustomSingleton<LoadSceneManager>
    {
        // 로딩 단계별 진행률 구간 (0~1)
        private const float PrepareEnd = 0.05f;   // 이전 씬 정리 완료
        private const float SceneLoadEnd = 0.9f;  // 어드레서블 씬 로드 + 활성화 완료
        private const float CallbackEnd = 0.95f;  // 완료 콜백 실행 완료 → 이후 100%

        private event Action sceneLoadAction;

        public void BindSceneAction(Action cb)
        {
            sceneLoadAction += cb;
        }

        public async void LoadScene(string sceneName, Action<AsyncOperationHandle<SceneInstance>> onComplete=null)
        {
            // 1단계: 이전 씬 정리
            sceneLoadAction?.Invoke();
            sceneLoadAction = null;
            if(UIManager.ExistInstance())
                 UIManager.I.CloseAllView();
            var loading = UILoadingPopup.NormalLoadStart();
            loading?.SetProgress(PrepareEnd);

            try
            {
                // 2단계: 씬 로드 (의존 번들 로드 → 씬 로드 → 활성화)
                var handler = Addressables.LoadSceneAsync(sceneName);
                if(onComplete!=null)
                    handler.Completed += onComplete; // 기존과 동일하게 로드 완료 시점에 실행

                while (!handler.IsDone)
                {
                    loading?.SetProgress(Mathf.Lerp(PrepareEnd, SceneLoadEnd, handler.PercentComplete));
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                await handler.Task;

                if (handler.Status != AsyncOperationStatus.Succeeded)
                    Debug.LogError($"[LoadSceneManager] '{sceneName}' 씬 로드 실패: {handler.OperationException}");

                // 3단계: 완료 콜백까지 실행됨
                loading?.SetProgress(CallbackEnd);

                // 4단계: 100%까지 차오른 뒤 닫기
                if (loading != null)
                    await loading.CompleteAsync();
            }
            finally
            {
                if (loading != null)
                    loading.Close();
            }
        }
    }
}
