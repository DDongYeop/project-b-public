using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class ResourceManager : IManager
{
    public async UniTask<T> InstantiateUIAsync<T>(string key, Transform parent = null) where T : UIBase
    {
        var obj = await Addressables.InstantiateAsync(key, parent);

        if (obj.TryGetComponent(out T templete) is false)
        {
            Addressables.ReleaseInstance(obj);
            return default;
        }

        return templete;
    }

    public async UniTask<T> InstantiateAsync<T>(string key, Transform parent = null) where T : Component
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogError($"[ResourceManager] InstantiateAsync failed. key is null or empty. Type={typeof(T).Name}");
            return default;
        }

        var obj = await Addressables.InstantiateAsync(key, parent);
        if (obj == null)
        {
            Debug.LogError($"[ResourceManager] InstantiateAsync failed. key={key}");
            return default;
        }

        if (obj.TryGetComponent(out T component) is false)
        {
            Debug.LogError($"[ResourceManager] {typeof(T).Name} not found on \"{key}\".");
            Addressables.ReleaseInstance(obj);
            return default;
        }

        return component;
    }

    /// <summary>
    /// CSV(TextAsset)를 동기로 읽어 파싱한다. 텍스트를 꺼낸 뒤 핸들은 바로 해제한다.
    /// </summary>
    public CsvTable LoadCsv(string key)
    {
        var handle = Addressables.LoadAssetAsync<TextAsset>(key);
        var textAsset = handle.WaitForCompletion();

        if (handle.Status != AsyncOperationStatus.Succeeded || textAsset == null)
        {
            Addressables.Release(handle);
            return null;
        }

        var table = CsvTable.Parse(Path.GetFileNameWithoutExtension(key), textAsset.text);
        Addressables.Release(handle);
        return table;
    }

    public async UniTask<T> InstantiateUIByGuidAsync<T>(string guid, Transform parent = null)
    {
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogError($"[ResourceManager] InstantiateUIByGuidAsync failed. guid is null or empty. Type={typeof(T).Name}");
            return default;
        }

        var obj = await Addressables.InstantiateAsync(new AssetReference(guid), parent);

        if (obj.TryGetComponent(out T templete) is false)
        {
            Addressables.ReleaseInstance(obj);
            return default;
        }

        return templete;
    }

    public async UniTask<(T asset, AsyncOperationHandle<T> handle)> LoadAsync<T>(string key)
    {
        var handle = Addressables.LoadAssetAsync<T>(key);
        var asset = await handle;
        return (asset, handle);
    }

    public async UniTask<(T asset, AsyncOperationHandle<T> handle)> LoadByGuidAsync<T>(string guid)
    {
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogError($"[ResourceManager] LoadByGuidAsync failed. guid is null or empty. Type={typeof(T).Name}");
            return (default, default);
        }

        var handle = Addressables.LoadAssetAsync<T>(new AssetReference(guid));
        var asset = await handle;
        return (asset, handle);
    }

    /// <summary>LoadAsync로 받은 에셋 해제용. InstantiateAsync로 만든 인스턴스는 ReleaseInstance를 써야 한다.</summary>
    public void Release<T>(T obj)
    {
        Addressables.Release(obj);
    }

    /// <summary>InstantiateAsync로 만든 인스턴스 해제. 이미 파괴됐으면 무시.</summary>
    public void ReleaseInstance(GameObject obj)
    {
        if (obj == null)
            return;

        Addressables.ReleaseInstance(obj);
    }

    public void Release<T>(AsyncOperationHandle<T> handle)
    {
        Addressables.Release(handle);
    }

    private readonly List<AsyncOperationHandle<GameObject>> preloadHandles = new();

    /// <summary>
    /// 프리팹을 미리 불러와 둔다 (로딩 화면). 이후 InstantiateAsync가 바로 끝난다. 핸들은 게임 종료 때 해제.
    /// </summary>
    public async UniTask PreloadAsync(IReadOnlyList<string> keys, System.Action<float> onProgress = null)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            var key = keys[i];
            if (string.IsNullOrEmpty(key) is false)
            {
                var handle = Addressables.LoadAssetAsync<GameObject>(key);
                while (handle.IsDone is false)   // 실패해도 예외 없이 상태만 확인
                    await UniTask.Yield();
                if (handle.Status == AsyncOperationStatus.Succeeded)
                    preloadHandles.Add(handle);
                else
                {
                    Debug.LogError($"[ResourceManager] Preload failed. key={key}");
                    Addressables.Release(handle);
                }
            }

            onProgress?.Invoke((i + 1f) / keys.Count);
        }
    }

    public void Awake()
    {
    }

    public void OnDestory()
    {
        foreach (var handle in preloadHandles)
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }

        preloadHandles.Clear();
    }

    public void Start()
    {
    }
}
