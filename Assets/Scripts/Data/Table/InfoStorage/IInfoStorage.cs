using System;
using System.Collections.Generic;

/// <summary>
/// 테이블 하나의 저장소 (타입을 모르는 쪽에서 쓰는 공통 부분: 로드·검사).
/// </summary>
public interface IInfoStorage
{
    Type InfoType { get; }
    string FileName { get; }
    bool IsLoaded { get; }
    int Count { get; }

    /// <param name="loadTable">파일 이름 → 파싱된 CSV. 없으면 null.</param>
    void Load(Func<string, CsvTable> loadTable);
    void Clear();

    bool ContainsUID(int uid);
    object GetRow(int index);

    /// <summary>index번째 행의 CSV 줄 번호 (에러 메시지용)</summary>
    int GetLine(int index);
}

/// <summary>
/// 테이블 하나의 저장소 (조회).
/// 기본 구현은 InfoStorage&lt;T&gt;. 특별한 인덱스·캐시가 필요한 테이블은 직접 구현해서 GlobalInfoStorage.Register로 바꿔 끼울 수 있다.
/// </summary>
public interface IInfoStorage<T> : IInfoStorage where T : class
{
    bool TryGet(int uid, out T data);

    /// <summary>없으면 null</summary>
    T Get(int uid);

    /// <summary>전체 (CSV 줄 순서)</summary>
    IReadOnlyList<T> GetAll();

    /// <summary>
    /// field 값이 value인 행 전부 (CSV 줄 순서). 필드별 인덱스를 한 번 만들어 캐싱한다.
    /// 예: GetAllBy(nameof(EntitySkillData.EntityId), 1)
    /// </summary>
    IReadOnlyList<T> GetAllBy(string field, int value);

    T Find(Predicate<T> match);
    List<T> Where(Predicate<T> match);
}
