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

    public void Release<T>(T obj)
    {
        Addressables.Release(obj);
    }

    public void ReleaseInstance(GameObject obj)
    {
        Addressables.ReleaseInstance(obj);
    }

    public void Release<T>(AsyncOperationHandle<T> handle)
    {
        Addressables.Release(handle);
    }

    public void Awake()
    {
    }

    public void OnDestory()
    {
    }

    public void Start()
    {
    }
}
