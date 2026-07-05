using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private static GameManager instance = null;

    public static GameManager Instance
    {
        get
        {
            if (instance == null)
                instance = new();
            return instance;
        }
    }

    private List<IManager> managerList;

    public UIManager UI = new();
    public ResourceManager Resource = new();
    public StageManager Stage = new();
    public ProjectSettingManager ProjectSetting = new();

    private void Awake()
    {
        managerList = GetManagerList();
        managerList?.ForEach(m => m.Awake());
    }

    private void Start()
    {
        managerList?.ForEach(m => m.Start());  
    } 

    private void OnDestroy()
    {
        managerList?.ForEach(m => m.OnDestory());
    }

    private List<IManager> GetManagerList()
    {
        var managers = new List<IManager>()
        {
            UI,
            Resource,
            Stage,
            ProjectSetting,
        };

        return managers;
    }
}
