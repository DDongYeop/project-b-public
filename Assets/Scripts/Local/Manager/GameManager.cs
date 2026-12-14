using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private static GameManager instance = null;

    public static GameManager Instance => instance;

    private List<IManager> managerList;

    public UIManager UI = new();
    public ResourceManager Resource = new();
    public SoundManager Sound = new();
    public TableManager Table = new();
    public StageManager Stage = new();
    public ProjectSettingManager ProjectSetting = new();
    public PlayerDataManager PlayerData = new();
    public FlowManager Flow = new();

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
            Sound,
            ProjectSetting,
            Table,
            Stage,
            PlayerData,
            Flow,   // 마지막: 다른 매니저가 준비된 뒤 로딩 화면부터 시작
        };

        return managers;
    }
}
