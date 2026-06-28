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
            Addressables.Release(obj);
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
        var handle = Addressables.LoadAssetAsync<T>(new AssetReference(guid));
        var asset = await handle;
        return (asset, handle);
    }

    public void Release<T>(T obj)
    {
        Addressables.Release(obj);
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
