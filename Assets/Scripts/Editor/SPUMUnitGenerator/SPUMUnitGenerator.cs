using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SPUM 유닛을 레시피(종족·장비·무기)대로 조립해서 프리팹으로 만든다.
/// SPUM 툴(플레이 모드 UI)에서 파츠를 고르고 저장하는 과정을 코드로 대신한다.
///
/// 결과물
///  - Assets/Assets/Prefab/Entity/SPUM/SPUM_{Key}.prefab : 외형(SPUM 유닛)
///  - Assets/Assets/Prefab/Entity/{Key}.prefab          : 게임용 엔티티 (EntityBaseFSM + 위 외형). Entity.csv의 PrefabAddress로 쓴다.
///
/// 새 캐릭터는 Recipes에 한 줄 추가하고 메뉴 Tools > Project B > SPUM > Generate Units 를 다시 누르면 된다.
/// </summary>
public static class SPUMUnitGenerator
{
    private const string BaseUnitPath = "Assets/SPUM/Resources/Units/SPUM_20260719231253215.prefab";
    private const string PlayerPrefabPath = "Assets/Assets/Prefab/Entity/Player.prefab";
    private const string EntityDirectory = "Assets/Assets/Prefab/Entity";
    private const string SpumDirectory = EntityDirectory + "/SPUM";
    private const string PackageIndexGlob = "Assets/SPUM/Resources/Addons";

    private const string UnitType = "Unit";
    private const string DirRight = "Right";
    private const string DirLeft = "Left";
    private const string DirFront = "Front";

    /// <summary>바꾸는 파츠 종류. 레시피에 없는 종류는 비운다.</summary>
    private static readonly string[] PartTypes = { "Body", "Eye", "Hair", "FaceHair", "Cloth", "Pant", "Helmet", "Armor", "Back", "Weapons" };

    private class UnitRecipe
    {
        public string Key;
        public string Body;
        public string Eye;
        public string Hair;
        public Color HairColor = Color.white;
        public string FaceHair;
        public string Cloth;
        public string Pant;
        public string Helmet;
        public string Armor;
        public string Back;
        public string WeaponRight;  // 오른손: 칼·도끼·창·지팡이 등
        public string WeaponLeft;   // 왼손: 방패·활
    }

    // 파츠 이름은 Assets/SPUM/Resources/Addons/{Legacy,Ver300}/Index.json 의 Name
    private static readonly UnitRecipe[] Recipes =
    {
        new()
        {
            Key = "Monster_Skeleton",
            Body = "Skelton_1", Eye = "Eye1",
            Pant = "Foot_2", Helmet = "Helmet_3",
            WeaponRight = "Sword_2",
        },
        new()
        {
            Key = "Monster_Goblin",
            Body = "Orc_1", Eye = "Eye3",
            Hair = "New_Hair_05", HairColor = new Color(0.25f, 0.2f, 0.15f),
            Cloth = "New_Cloth_02", Pant = "New_Pant_05",
            WeaponRight = "New_Weapon_05",
        },
        new()
        {
            Key = "Monster_Orc",
            Body = "Orc_2", Eye = "Eye2",
            Armor = "New_Armor_03", Pant = "New_Pant_03", Helmet = "New_Helmet_02",
            WeaponRight = "New_Weapon_04",
        },
        new()
        {
            Key = "Monster_ElfArcher",
            Body = "Elf_1", Eye = "Eye4",
            Hair = "New_Hair_12", HairColor = new Color(1f, 0.88f, 0.5f),
            Cloth = "New_Cloth_08", Pant = "New_Pant_08", Back = "BowBack_1",
            WeaponLeft = "New_Weapon_10",
        },
        new()
        {
            Key = "Monster_DevilMage",
            Body = "Devil_1", Eye = "Eye5",
            Cloth = "New_Cloth_10", Pant = "New_Pant_10",
            WeaponRight = "New_Weapon_03",
        },
    };

    [MenuItem("Tools/Project B/SPUM/Generate Units")]
    public static void GenerateAll()
    {
        var textures = LoadTextures();
        if (textures.Count == 0)
        {
            Debug.LogError("[SPUMUnitGenerator] SPUM package data not found.");
            return;
        }

        Directory.CreateDirectory(SpumDirectory);

        foreach (var recipe in Recipes)
        {
            var spumPath = $"{SpumDirectory}/SPUM_{recipe.Key}.prefab";
            if (BuildSpumUnit(recipe, textures, spumPath) is false)
                continue;

            BuildEntityPrefab(recipe.Key, spumPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[SPUMUnitGenerator] Generated {Recipes.Length} units.");
    }

    // ---------- SPUM 외형 ----------

    private static bool BuildSpumUnit(UnitRecipe recipe, List<SpumTextureData> textures, string savePath)
    {
        var root = PrefabUtility.LoadPrefabContents(BaseUnitPath);
        try
        {
            var unit = root.GetComponent<SPUM_Prefabs>();
            if (unit == null)
            {
                Debug.LogError($"[SPUMUnitGenerator] SPUM_Prefabs not found on {BaseUnitPath}");
                return false;
            }

            var tables = root.GetComponentsInChildren<SPUM_MatchingList>(true)
                .SelectMany(list => list.matchingTables)
                .Where(element => element.UnitType == UnitType)
                .ToList();

            foreach (var partType in PartTypes)
                ClearPart(unit, tables, partType);

            ApplyPart(unit, tables, textures, recipe, "Body", "", recipe.Body, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Eye", "", recipe.Eye, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Hair", "", recipe.Hair, recipe.HairColor);
            ApplyPart(unit, tables, textures, recipe, "FaceHair", "", recipe.FaceHair, recipe.HairColor);
            ApplyPart(unit, tables, textures, recipe, "Cloth", "", recipe.Cloth, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Pant", "", recipe.Pant, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Helmet", DirFront, recipe.Helmet, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Armor", "", recipe.Armor, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Back", "", recipe.Back, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Weapons", DirRight, recipe.WeaponRight, Color.white);
            ApplyPart(unit, tables, textures, recipe, "Weapons", DirLeft, recipe.WeaponLeft, Color.white);

            unit._code = $"SPUM_{recipe.Key}";
            unit.EditChk = false;
            root.name = unit._code;

            PrefabUtility.SaveAsPrefabAsset(root, savePath, out var success);
            if (success is false)
                Debug.LogError($"[SPUMUnitGenerator] Failed to save {savePath}");
            return success;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ClearPart(SPUM_Prefabs unit, List<MatchingElement> tables, string partType)
    {
        foreach (var element in tables.Where(e => e.PartType == partType))
        {
            if (element.renderer != null)
            {
                element.renderer.sprite = null;
                element.renderer.color = Color.white;
            }

            element.ItemPath = string.Empty;
            element.Color = Color.white;
        }

        unit.ImageElement.RemoveAll(e => e.UnitType == UnitType && e.PartType == partType);
    }

    private static void ApplyPart(SPUM_Prefabs unit, List<MatchingElement> tables, List<SpumTextureData> textures,
        UnitRecipe recipe, string partType, string dir, string textureName, Color color)
    {
        if (string.IsNullOrEmpty(textureName))
            return;

        var parts = textures.Where(t => t.UnitType == UnitType && t.PartType == partType && t.Name == textureName).ToList();
        if (parts.Count == 0)
        {
            Debug.LogError($"[SPUMUnitGenerator] {recipe.Key}: {partType} \"{textureName}\" not found in SPUM packages.");
            return;
        }

        foreach (var texture in parts)
        {
            var structure = texture.SubType == texture.Name ? partType : texture.SubType;
            var sprite = LoadSprite(texture.Path, texture.SubType);
            if (sprite == null)
            {
                Debug.LogError($"[SPUMUnitGenerator] {recipe.Key}: sprite not found. path={texture.Path}, name={texture.SubType}");
                continue;
            }

            bool isWeapon = partType == "Weapons";
            var targets = tables.Where(e =>
                e.PartType == partType
                && e.Structure == structure
                && (e.Dir ?? string.Empty) == dir
                && (isWeapon is false || e.PartSubType == texture.PartSubType)).ToList();

            if (targets.Count == 0)
                Debug.LogWarning($"[SPUMUnitGenerator] {recipe.Key}: no renderer for {partType}/{structure}/{dir}/{texture.PartSubType}");

            foreach (var element in targets)
            {
                element.renderer.sprite = sprite;
                element.renderer.color = color;
                element.ItemPath = texture.Path;
                element.Color = color;
            }

            unit.ImageElement.Add(new PreviewMatchingElement
            {
                UnitType = UnitType,
                PartType = partType,
                PartSubType = texture.PartSubType,
                Dir = dir,
                Structure = structure,
                ItemPath = texture.Path,
                MaskIndex = 0,
                Color = color,
            });
        }
    }

    private static Sprite LoadSprite(string resourcePath, string spriteName)
    {
        var sprites = Resources.LoadAll<Sprite>(resourcePath);
        if (sprites == null || sprites.Length == 0)
            return null;

        return sprites.FirstOrDefault(s => s.name == spriteName) ?? sprites[0];
    }

    private static List<SpumTextureData> LoadTextures()
    {
        var textures = new List<SpumTextureData>();
        foreach (var path in Directory.GetFiles(PackageIndexGlob, "Index.json", SearchOption.AllDirectories))
        {
            var package = JsonUtility.FromJson<SpumPackage>(File.ReadAllText(path));
            if (package?.SpumTextureData != null)
                textures.AddRange(package.SpumTextureData);
        }

        return textures;
    }

    // ---------- 게임용 엔티티 프리팹 ----------

    /// <summary>Player.prefab과 같은 구조: 루트(EntityBaseFSM) 아래 SPUM 유닛을 같은 위치·크기로 둔다.</summary>
    private static void BuildEntityPrefab(string key, string spumPath)
    {
        var spumAsset = AssetDatabase.LoadAssetAtPath<GameObject>(spumPath);
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        var referenceVisual = playerPrefab != null ? playerPrefab.GetComponentInChildren<SPUM_Prefabs>(true) : null;

        var root = new GameObject(key);
        try
        {
            root.AddComponent<EntityBaseFSM>();

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(spumAsset, root.transform);
            if (referenceVisual != null)
            {
                visual.transform.localPosition = referenceVisual.transform.localPosition;
                visual.transform.localRotation = referenceVisual.transform.localRotation;
                visual.transform.localScale = referenceVisual.transform.localScale;
            }

            var path = $"{EntityDirectory}/{key}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path, out var success);
            Debug.Log(success ? $"[SPUMUnitGenerator] Saved {path}" : $"[SPUMUnitGenerator] Failed to save {path}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
