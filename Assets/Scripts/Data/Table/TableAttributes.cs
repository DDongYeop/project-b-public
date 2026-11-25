using System;

/// <summary>
/// 이 클래스는 CSV 테이블 한 줄이다. GlobalInfoStorage가 자동으로 찾아서 읽는다.
/// 파일 이름은 Assets/Data/Table/ 기준. (예: [Table("Skill.csv")])
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class TableAttribute : Attribute
{
    public readonly string FileName;
    public TableAttribute(string fileName) => FileName = fileName;
}

/// <summary>
/// UID(조회 키, int 또는 enum)로 쓸 필드. 없으면 이름이 Id인 필드를 UID로 쓴다.
/// 둘 다 없으면 UID 없는 테이블 (GetAll / GetAllBy로만 조회).
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class UIDAttribute : Attribute
{
}

/// <summary>
/// 다른 테이블의 UID를 가리키는 필드. GlobalInfoStorage.Validate가 존재 여부를 검사한다.
/// (예: [TableRef(typeof(SkillData))] public int SkillId;)
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class TableRefAttribute : Attribute
{
    public readonly Type Target;
    public TableRefAttribute(Type target) => Target = target;
}

/// <summary>
/// 행 단위 검사가 필요한 데이터가 구현한다. 문제가 없으면 null을 돌려준다.
/// 다른 테이블은 GlobalInfoStorage로 찾으면 된다.
/// </summary>
public interface ITableValidatable
{
    string Validate();
}
