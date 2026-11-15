using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private static GameManager instance = null;

    public static GameManager Instance => instance;

    private List<IManager> managerList;

    public UIManager UI = new();
    public ResourceManager Resource = new();
    public TableManager Table = new();
    public StageManager Stage = new();
    public ProjectSettingManager ProjectSetting = new();

    private void Awake()
    {
        instance = this;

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
            ProjectSetting,
            Table,
            Stage,
        };

        return managers;
    }
}
