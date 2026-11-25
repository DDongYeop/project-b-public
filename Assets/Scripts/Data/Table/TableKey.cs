/// <summary>
/// CSV 테이블의 Addressables 주소. (Assets/Data 폴더가 Addressables에 등록되어 있음)
/// 일반 테이블의 파일 이름은 각 데이터 클래스의 [Table("...")]에 있다.
/// </summary>
public static class TableKey
{
    public const string Root = "Assets/Data/Table/";

    /// <summary>Key,Value 설정 테이블 (GlobalInfoStorage가 아니라 CsvMapper.MapKeyValue로 읽음)</summary>
    public const string ProjectSetting = Root + "ProjectSetting.csv";
}
